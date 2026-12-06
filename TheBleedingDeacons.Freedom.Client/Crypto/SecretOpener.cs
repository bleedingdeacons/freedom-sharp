// Copyright (c) The Bleeding Deacons. Licensed under the MIT license.

using System.Text.Json;
using TheBleedingDeacons.Freedom.Models;
using TheBleedingDeacons.Principle;
using TheBleedingDeacons.Principle.Keys;

namespace TheBleedingDeacons.Freedom.Client.Crypto;

/// <summary>
/// Opens a secret value the server sealed to this device.
/// </summary>
/// <remarks>
/// <para>The envelope is Principle's, the one Link and Monitor use too.</para>
/// <para><b>The key and version travel inside the seal</b>, and
/// <see cref="Open"/> refuses an envelope whose inner key or version is not the
/// one it arrived under, so a sealed value cannot be moved into another key's
/// place in a response.</para>
/// </remarks>
public static class SecretOpener
{
	/// <summary>
	/// The plaintext of a sealed value, or null when it cannot be opened: sealed
	/// to another key, altered on the way, or holding another key or version
	/// than the entry it arrived in.
	/// </summary>
	/// <param name="entry">The entry as the server sent it.</param>
	/// <param name="keys">This device's keys.</param>
	/// <returns>The value, or null.</returns>
	public static string? Open(ValueEntry entry, DeviceKeys keys)
	{
		ArgumentNullException.ThrowIfNull(entry);
		ArgumentNullException.ThrowIfNull(keys);

		if (entry is not { V: { } v, C: { } c, P: { } p })
		{
			return null;
		}

		var json = EnvelopeOpener.Open(new Envelope(v, c, p), keys, EnvelopePurpose.FreedomValue);

		return json is null ? null : ValueIn(json, entry);
	}

	private static string? ValueIn(string json, ValueEntry entry)
	{
		try
		{
			using var opened = JsonDocument.Parse(json);
			var root = opened.RootElement;

			var isThisEntry = root.ValueKind == JsonValueKind.Object
				&& root.TryGetProperty("key", out var key)
				&& key.ValueKind == JsonValueKind.String
				&& string.Equals(key.GetString(), entry.Key, StringComparison.Ordinal)
				&& root.TryGetProperty("version", out var version)
				&& version.ValueKind == JsonValueKind.Number
				&& version.TryGetInt64(out var number)
				&& number == entry.Version;

			return isThisEntry && root.TryGetProperty("value", out var value) && value.ValueKind == JsonValueKind.String
				? value.GetString()
				: null;
		}
		catch (JsonException)
		{
			return null;
		}
	}
}
