using System;
using System.Reflection;
using Confluent.Kafka;
using Foundatio.Messaging;
using Xunit;

namespace Foundatio.Kafka.Tests.Messaging;

public class KafkaMessageBusOptionsTests
{
    [Fact]
    public void OAuthBearerTokenRefreshHandler_WhenRefreshRequested_InvokesHandler()
    {
        var invoked = false;
        string? receivedConfig = null;
        IClient? receivedClient = null;

        using var messageBus = new KafkaMessageBus(o =>
        {
            o.BootstrapServers("127.0.0.1:9092");
            o.OAuthBearerTokenRefreshHandler((client, config) =>
            {
                invoked = true;
                receivedClient = client;
                receivedConfig = config;
            });

            return o;
        });

        using var client = new ProducerBuilder<Null, Null>(new ProducerConfig
        {
            BootstrapServers = "127.0.0.1:9092",
            SecurityProtocol = SecurityProtocol.SaslPlaintext,
            SaslMechanism = SaslMechanism.OAuthBearer
        }).Build();

        var handler = typeof(KafkaMessageBus).GetMethod("LogOAuthBearerTokenRefreshHandler", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(handler);
        handler.Invoke(messageBus, [client, "test-config"]);

        Assert.True(invoked);
        Assert.Same(client, receivedClient);
        Assert.Equal("test-config", receivedConfig);
    }

    [Fact]
    public void OAuthBearerTokenRefreshHandler_WhenHandlerThrows_ReportsTokenFailure()
    {
        using var messageBus = new KafkaMessageBus(o =>
        {
            o.BootstrapServers("127.0.0.1:9092");
            o.OAuthBearerTokenRefreshHandler((_, _) => throw new InvalidOperationException("token refresh failed"));

            return o;
        });

        using var client = new ProducerBuilder<Null, Null>(new ProducerConfig
        {
            BootstrapServers = "127.0.0.1:9092",
            SecurityProtocol = SecurityProtocol.SaslPlaintext,
            SaslMechanism = SaslMechanism.OAuthBearer
        }).Build();

        var handler = typeof(KafkaMessageBus).GetMethod("LogOAuthBearerTokenRefreshHandler", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(handler);

        var ex = Record.Exception(() => handler.Invoke(messageBus, [client, "test-config"]));
        Assert.Null(ex);
    }
}
