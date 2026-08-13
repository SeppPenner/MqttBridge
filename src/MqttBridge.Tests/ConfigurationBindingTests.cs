// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConfigurationBindingTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the binding of a configuration file to the <see cref="MqttServiceConfiguration" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace MqttBridge.Tests;

/// <summary>
/// A class to test the binding of a configuration file to the <see cref="MqttServiceConfiguration"/> class.
/// </summary>
[TestClass]
public class ConfigurationBindingTests
{
    /// <summary>
    /// Checks whether the configuration file the application ships with fills the bridge user. Up to version
    /// 1.0.8.0 it declared the bridge user as a JSON array, which left all three values empty.
    /// </summary>
    [TestMethod]
    public void TheShippedConfigurationFileFillsTheBridgeUser()
    {
        var configuration = TestDataProvider.BindShippedConfigurationFile();

        Assert.AreEqual("Hans", configuration.BridgeUser.UserName);
        Assert.AreEqual("Test", configuration.BridgeUser.Password);
        Assert.AreEqual("Hans", configuration.BridgeUser.ClientId);
    }

    /// <summary>
    /// Checks whether the configuration file the application ships with fills the users and the remaining values.
    /// </summary>
    [TestMethod]
    public void TheShippedConfigurationFileFillsTheUsersAndTheEndpoints()
    {
        var configuration = TestDataProvider.BindShippedConfigurationFile();

        Assert.AreEqual(1, configuration.Users.Count);
        Assert.AreEqual("Hans", configuration.Users[0].UserName);
        Assert.AreEqual("Test", configuration.Users[0].Password);
        Assert.AreEqual(1883, configuration.Port);
        Assert.AreEqual(8883, configuration.TlsPort);
        Assert.AreEqual("mqtt.test.de", configuration.BridgeUrl);
        Assert.AreEqual(8883, configuration.BridgePort);
        Assert.AreEqual(30000, configuration.DelayInMilliSeconds);
        Assert.IsTrue(configuration.UseTls);
    }

    /// <summary>
    /// Checks whether the configuration file the application ships with passes the validation, so that the
    /// application starts with the file it was delivered with.
    /// </summary>
    [TestMethod]
    public void TheShippedConfigurationFileIsValid()
    {
        Assert.IsTrue(TestDataProvider.BindShippedConfigurationFile().IsValid());
    }

    /// <summary>
    /// Checks that a bridge user written as a JSON array does not bind. This is the bug the configuration files
    /// carried up to version 1.0.8.0, the bridge connected without user name, password and client identifier.
    /// </summary>
    [TestMethod]
    public void ABridgeUserWrittenAsAJsonArrayStaysEmpty()
    {
        const string json = """
        {
            "MqttBridge": {
                "BridgeUser": [
                    {
                        "UserName": "Hans",
                        "Password": "Test",
                        "ClientId": "Hans"
                    }
                ]
            }
        }
        """;

        var configuration = TestDataProvider.BindJson(json);

        Assert.AreEqual(string.Empty, configuration.BridgeUser.UserName);
        Assert.AreEqual(string.Empty, configuration.BridgeUser.Password);
        Assert.AreEqual(string.Empty, configuration.BridgeUser.ClientId);
    }

    /// <summary>
    /// Checks whether a bridge user written as a JSON object binds. This is the shape both configuration files use
    /// since version 1.0.9.0.
    /// </summary>
    [TestMethod]
    public void ABridgeUserWrittenAsAJsonObjectBinds()
    {
        const string json = """
        {
            "MqttBridge": {
                "BridgeUser": {
                    "UserName": "Hans",
                    "Password": "Test",
                    "ClientId": "Hans"
                }
            }
        }
        """;

        var configuration = TestDataProvider.BindJson(json);

        Assert.AreEqual("Hans", configuration.BridgeUser.UserName);
        Assert.AreEqual("Test", configuration.BridgeUser.Password);
        Assert.AreEqual("Hans", configuration.BridgeUser.ClientId);
    }

    /// <summary>
    /// Checks whether a section that is missing completely leaves the defaults of the configuration class in
    /// place. The application binds by section name, a renamed assembly therefore silently gets the defaults.
    /// </summary>
    [TestMethod]
    public void AMissingSectionLeavesTheDefaults()
    {
        const string json = """
        {
            "SomeOtherService": {
                "Port": 1234
            }
        }
        """;

        var configuration = TestDataProvider.BindJson(json);

        Assert.AreEqual(1883, configuration.Port);
        Assert.AreEqual(0, configuration.Users.Count);
        Assert.AreEqual(string.Empty, configuration.BridgeUrl);
    }
}
