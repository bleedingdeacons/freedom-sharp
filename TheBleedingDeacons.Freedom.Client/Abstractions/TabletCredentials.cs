// Copyright (c) The Bleeding Deacons. Licensed under the MIT license.

namespace TheBleedingDeacons.Freedom.Client.Abstractions;

/// <summary>
/// What a signed-in device keeps: its token and its private keys.
/// </summary>
/// <param name="Token">The bearer token.</param>
/// <param name="TabletId">The server's id for this device.</param>
/// <param name="Keys">The private keys every secret is sealed to, as Principle's <c>DeviceKeys.Export()</c> writes them.</param>
public sealed record TabletCredentials(string Token, long TabletId, string Keys)
{
	/// <summary>Hides the token and the keys from logs and debugger displays.</summary>
	public override string ToString() => $"TabletCredentials {{ TabletId = {TabletId} }}";
}
