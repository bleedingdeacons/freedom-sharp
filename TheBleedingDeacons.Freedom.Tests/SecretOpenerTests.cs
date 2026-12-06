// Copyright (c) The Bleeding Deacons. Licensed under the MIT license.

using TheBleedingDeacons.Freedom.Client.Crypto;
using TheBleedingDeacons.Freedom.Models;
using TheBleedingDeacons.Freedom.Tests.Support;
using TheBleedingDeacons.Principle;
using TheBleedingDeacons.Principle.Keys;

namespace TheBleedingDeacons.Freedom.Tests;

/// <summary>
/// Opening what the plugin seals. The envelope itself is Principle's, and its
/// test vectors are what hold the two languages together; what is tested here
/// is the part that is Freedom's own.
/// </summary>
public sealed class SecretOpenerTests
{
	private static readonly DeviceKeys Keys = DeviceKeys.Generate();

	[Theory]
	[InlineData("correct horse battery staple")]
	[InlineData("")]
	[InlineData("pässwörd ✓")]
	public void ItOpensWhatThePluginSeals(string value)
	{
		Assert.Equal(value, SecretOpener.Open(Sealing.Seal("smtp.password", 42, value, Keys.KemPublicKey), Keys));
	}

	[Fact]
	public void AnotherDevicesKeyOpensNothing()
	{
		var entry = Sealing.Seal("smtp.password", 42, "secret", Keys.KemPublicKey);

		Assert.Null(SecretOpener.Open(entry, DeviceKeys.Generate()));
	}

	[Fact]
	public void ASealedValueCannotBeMovedToAnotherKeyOrVersion()
	{
		var entry = Sealing.Seal("smtp.password", 42, "secret", Keys.KemPublicKey);

		Assert.Null(SecretOpener.Open(As(entry, key: "unity.api_key"), Keys));
		Assert.Null(SecretOpener.Open(As(entry, version: 43), Keys));
	}

	[Fact]
	public void ATamperedPayloadDoesNotOpen()
	{
		var entry = Sealing.Seal("smtp.password", 42, "secret", Keys.KemPublicKey);
		var bytes = Convert.FromBase64String(entry.P!);
		bytes[^1] ^= 0x01;

		Assert.Null(SecretOpener.Open(As(entry, p: Convert.ToBase64String(bytes)), Keys));
	}

	[Fact]
	public void AnotherKindOfEnvelopeDoesNotOpen()
	{
		const string json = """{"key":"smtp.password","version":42,"value":"secret"}""";

		Assert.Null(SecretOpener.Open(Entry(json, EnvelopePurpose.LinkMessage), Keys));
		Assert.Equal("secret", SecretOpener.Open(Entry(json, EnvelopePurpose.FreedomValue), Keys));
	}

	[Theory]
	[InlineData("not json")]
	[InlineData("[]")]
	[InlineData("""{"key":"smtp.password","version":42}""")]
	[InlineData("""{"key":"smtp.password","version":42,"value":7}""")]
	[InlineData("""{"key":"smtp.password","version":"42","value":"secret"}""")]
	[InlineData("""{"key":7,"version":42,"value":"secret"}""")]
	[InlineData("""{"value":"secret"}""")]
	public void AnythingElseInsideTheSealIsNotAValue(string json)
	{
		Assert.Null(SecretOpener.Open(Entry(json, EnvelopePurpose.FreedomValue), Keys));
	}

	[Theory]
	[InlineData(null, "YQ==", "YQ==")]
	[InlineData(1, null, "YQ==")]
	[InlineData(1, "YQ==", null)]
	[InlineData(1, "not base64!", "YQ==")]
	[InlineData(1, "YQ==", "YQ==")]
	[InlineData(2, "YQ==", "YQ==")]
	public void MalformedFieldsOpenNothing(int? v, string? c, string? p)
	{
		Assert.Null(SecretOpener.Open(new ValueEntry { Key = "x", Version = 1, Secret = true, V = v, C = c, P = p }, Keys));
	}

	private static ValueEntry Entry(string json, string purpose)
	{
		Assert.True(XWingPublicKey.TryParse(Keys.KemPublicKey, out var key));
		var envelope = EnvelopeSealer.Seal(json, key, purpose);

		return new ValueEntry { Key = "smtp.password", Version = 42, Secret = true, V = envelope.V, C = envelope.C, P = envelope.P };
	}

	private static ValueEntry As(ValueEntry entry, string? key = null, long? version = null, string? p = null) =>
		new() { Key = key ?? entry.Key, Version = version ?? entry.Version, Secret = true, V = entry.V, C = entry.C, P = p ?? entry.P };
}
