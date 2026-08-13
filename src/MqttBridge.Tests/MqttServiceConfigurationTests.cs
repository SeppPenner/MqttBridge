// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MqttServiceConfigurationTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="MqttServiceConfiguration" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace MqttBridge.Tests;

/// <summary>
/// A class to test the <see cref="MqttServiceConfiguration"/> class.
/// </summary>
[TestClass]
public class MqttServiceConfigurationTests
{
    /// <summary>
    /// Checks whether a fully filled configuration passes the validation.
    /// </summary>
    [TestMethod]
    public void IsValidReturnsTrueForAValidConfiguration()
    {
        Assert.IsTrue(TestDataProvider.GetValidConfiguration().IsValid());
    }

    /// <summary>
    /// Checks whether a port below the valid range and a port above it are both rejected.
    /// </summary>
    [TestMethod]
    public void IsValidThrowsForAPortOutsideTheValidRange()
    {
        var configuration = TestDataProvider.GetValidConfiguration();
        configuration.Port = 0;
        var exception = Assert.ThrowsExactly<Exception>(() => { _ = configuration.IsValid(); });
        Assert.AreEqual("The port is invalid.", exception.Message);

        configuration.Port = 65536;
        exception = Assert.ThrowsExactly<Exception>(() => { _ = configuration.IsValid(); });
        Assert.AreEqual("The port is invalid.", exception.Message);
    }

    /// <summary>
    /// Checks whether a configuration without any user is rejected. Without users no client can connect to the
    /// local server, because <see cref="MqttService"/> only accepts users from the configuration.
    /// </summary>
    [TestMethod]
    public void IsValidThrowsWithoutAnyUser()
    {
        var configuration = TestDataProvider.GetValidConfiguration();
        configuration.Users = [];
        var exception = Assert.ThrowsExactly<Exception>(() => { _ = configuration.IsValid(); });
        Assert.AreEqual("The users are invalid.", exception.Message);
    }

    /// <summary>
    /// Checks whether a heartbeat delay of zero is rejected. It is passed to a delay in the background loop, so
    /// zero would turn the heartbeat into a busy loop.
    /// </summary>
    [TestMethod]
    public void IsValidThrowsForANonPositiveHeartbeatDelay()
    {
        var configuration = TestDataProvider.GetValidConfiguration();
        configuration.DelayInMilliSeconds = 0;
        var exception = Assert.ThrowsExactly<Exception>(() => { _ = configuration.IsValid(); });
        Assert.AreEqual("The heartbeat delay is invalid.", exception.Message);
    }

    /// <summary>
    /// Checks whether a TLS port outside the valid range is rejected.
    /// </summary>
    [TestMethod]
    public void IsValidThrowsForATlsPortOutsideTheValidRange()
    {
        var configuration = TestDataProvider.GetValidConfiguration();
        configuration.TlsPort = 65536;
        var exception = Assert.ThrowsExactly<Exception>(() => { _ = configuration.IsValid(); });
        Assert.AreEqual("The TLS port is invalid.", exception.Message);
    }

    /// <summary>
    /// Checks whether a missing bridge server URL is rejected.
    /// </summary>
    [TestMethod]
    public void IsValidThrowsForAMissingBridgeUrl()
    {
        var configuration = TestDataProvider.GetValidConfiguration();
        configuration.BridgeUrl = " ";
        var exception = Assert.ThrowsExactly<Exception>(() => { _ = configuration.IsValid(); });
        Assert.AreEqual("The bridge server URL is invalid.", exception.Message);
    }

    /// <summary>
    /// Checks whether a bridge port outside the valid range is rejected.
    /// </summary>
    [TestMethod]
    public void IsValidThrowsForABridgePortOutsideTheValidRange()
    {
        var configuration = TestDataProvider.GetValidConfiguration();
        configuration.BridgePort = 0;
        var exception = Assert.ThrowsExactly<Exception>(() => { _ = configuration.IsValid(); });
        Assert.AreEqual("The bridge port is invalid.", exception.Message);
    }

    /// <summary>
    /// Checks whether a bridge user without any value at all is rejected. That is the state a configuration file
    /// produces which declares the bridge user as a JSON array instead of an object.
    /// </summary>
    [TestMethod]
    public void IsValidThrowsForAnUnconfiguredBridgeUser()
    {
        var configuration = TestDataProvider.GetValidConfiguration();
        configuration.BridgeUser = new BridgeUser();
        var exception = Assert.ThrowsExactly<Exception>(() => { _ = configuration.IsValid(); });
        Assert.AreEqual("The bridge user is invalid.", exception.Message);
    }

    /// <summary>
    /// Checks whether a bridge user that carries only a client identifier is accepted. Bridge servers that allow
    /// anonymous clients need no user name and no password, so the validation must not ask for them.
    /// </summary>
    [TestMethod]
    public void IsValidAcceptsABridgeUserWithOnlyAClientId()
    {
        var configuration = TestDataProvider.GetValidConfiguration();
        configuration.BridgeUser = new BridgeUser
        {
            ClientId = "Hans"
        };

        Assert.IsTrue(configuration.IsValid());
    }

    /// <summary>
    /// Checks the default values of a configuration that was never filled. They are the fallback for every value
    /// the configuration file does not contain.
    /// </summary>
    [TestMethod]
    public void ANewConfigurationCarriesTheDocumentedDefaults()
    {
        var configuration = new MqttServiceConfiguration();

        Assert.AreEqual(1883, configuration.Port);
        Assert.AreEqual(8883, configuration.TlsPort);
        Assert.AreEqual(8883, configuration.BridgePort);
        Assert.AreEqual(30000, configuration.DelayInMilliSeconds);
        Assert.AreEqual(string.Empty, configuration.BridgeUrl);
        Assert.IsTrue(configuration.UseTls);
        Assert.AreEqual(0, configuration.Users.Count);
    }
}
