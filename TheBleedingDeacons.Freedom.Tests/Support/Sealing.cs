// Copyright (c) The Bleeding Deacons. Licensed under the MIT license.

using System.Text.Json;
using TheBleedingDeacons.Freedom.Models;
using TheBleedingDeacons.Principle;

namespace TheBleedingDeacons.Freedom.Tests.Support;

/// <summary>
/// The Freedom plugin's <c>ValueSealer::seal()</c>: JSON of
/// <c>{key, version, value}</c> in Principle's envelope, for the purpose
/// <c>freedom-value</c>. Linked into the Specs project too; nothing can
/// reference a test project.
/// </summary>
public static class Sealing
{
	public static ValueEntry Seal(string key, long version, string value, string publicKey)
	{
		if (!XWingPublicKey.TryParse(publicKey, out var recipient))
		{
			throw new ArgumentException("Not an X-Wing public key.", nameof(publicKey));
		}

		var json = JsonSerializer.Serialize(new Dictionary<string, object>(StringComparer.Ordinal) { ["key"] = key, ["version"] = version, ["value"] = value });
		var envelope = EnvelopeSealer.Seal(json, recipient, EnvelopePurpose.FreedomValue);

		return new ValueEntry { Key = key, Version = version, Secret = true, V = envelope.V, C = envelope.C, P = envelope.P };
	}
}
