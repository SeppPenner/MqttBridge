// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestDataProvider.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class that provides the test data used by all test classes.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace MqttBridge.Tests;

/// <summary>
/// A class that provides the test data used by all test classes.
/// </summary>
public static class TestDataProvider
{
    /// <summary>
    /// The name of the configuration section the application binds. It is the assembly name of the application,
    /// see <see cref="Program.ServiceName"/>.
    /// </summary>
    public const string SectionName = "MqttBridge";

    /// <summary>
    /// The configuration file the application ships with, copied to the output directory by the project file.
    /// </summary>
    public static string ShippedConfigurationFile => Path.Combine("TestData", "appsettings.json");

    /// <summary>
    /// Gets a valid configuration. The values are the ones the shipped configuration file contains.
    /// </summary>
    /// <returns>A valid <see cref="MqttServiceConfiguration"/>.</returns>
    public static MqttServiceConfiguration GetValidConfiguration()
    {
        return new MqttServiceConfiguration
        {
            Port = 1883,
            Users =
            [
                new User
                {
                    UserName = "Hans",
                    Password = "Test"
                }
            ],
            DelayInMilliSeconds = 30000,
            TlsPort = 8883,
            BridgeUrl = "mqtt.test.de",
            BridgePort = 8883,
            UseTls = true,
            BridgeUser = new BridgeUser
            {
                UserName = "Hans",
                Password = "Test",
                ClientId = "Hans"
            }
        };
    }

    /// <summary>
    /// Binds the given JSON to a new <see cref="MqttServiceConfiguration"/> the same way the application does.
    /// </summary>
    /// <param name="json">The JSON to bind.</param>
    /// <returns>The bound <see cref="MqttServiceConfiguration"/>.</returns>
    public static MqttServiceConfiguration BindJson(string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        var configuration = new ConfigurationBuilder().AddJsonStream(stream).Build();
        var serviceConfiguration = new MqttServiceConfiguration();
        configuration.GetSection(SectionName).Bind(serviceConfiguration);
        return serviceConfiguration;
    }

    /// <summary>
    /// Binds the configuration file the application ships with to a new <see cref="MqttServiceConfiguration"/>.
    /// </summary>
    /// <returns>The bound <see cref="MqttServiceConfiguration"/>.</returns>
    public static MqttServiceConfiguration BindShippedConfigurationFile()
    {
        var configuration = new ConfigurationBuilder().AddJsonFile(ShippedConfigurationFile, false, false).Build();
        var serviceConfiguration = new MqttServiceConfiguration();
        configuration.GetSection(SectionName).Bind(serviceConfiguration);
        return serviceConfiguration;
    }
}
