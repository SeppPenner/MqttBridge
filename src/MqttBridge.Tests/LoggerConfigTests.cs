// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LoggerConfigTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="LoggerConfig" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace MqttBridge.Tests;

/// <summary>
/// A class to test the <see cref="LoggerConfig"/> class.
/// </summary>
[TestClass]
public class LoggerConfigTests
{
    /// <summary>
    /// Checks whether a logger configuration is returned for a given logger type.
    /// </summary>
    [TestMethod]
    public void GetLoggerConfigurationReturnsAConfigurationForAGivenType()
    {
        var loggerConfiguration = LoggerConfig.GetLoggerConfiguration(nameof(MqttService));

        Assert.IsNotNull(loggerConfiguration);
        Assert.IsNotNull(loggerConfiguration.CreateLogger());
    }

    /// <summary>
    /// Checks whether the exception for a missing logger type carries the message as message and the parameter
    /// name as parameter name. Both were swapped up to version 1.0.8.0.
    /// </summary>
    [TestMethod]
    public void GetLoggerConfigurationThrowsForAnEmptyType()
    {
        var exception = Assert.ThrowsExactly<ArgumentException>(() => LoggerConfig.GetLoggerConfiguration(" "));

        Assert.AreEqual("type", exception.ParamName);
        StringAssert.StartsWith(exception.Message, "The type of logger must be given.");
    }
}
