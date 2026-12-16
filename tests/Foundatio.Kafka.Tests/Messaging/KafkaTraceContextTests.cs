using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using Confluent.Kafka;
using Foundatio.Messaging;
using Foundatio.Serializer;
using Foundatio.Tests.Messaging;
using Foundatio.Tests.Utility;
using Xunit;

namespace Foundatio.Kafka.Tests.Messaging;

public class KafkaTraceContextTests : KafkaMessageBusTestBase
{
    private static readonly string MessageTypeName = $"{typeof(SimpleMessageA).FullName}, {typeof(SimpleMessageA).Assembly.GetName().Name}";

    public KafkaTraceContextTests(ITestOutputHelper output) : base(output) { }

    [Fact]
    public async Task SubscribeAsync_WithCamelCaseCorrelationIdHeader_ContinuesTraceAsync()
    {
        using var collector = new ActivityCollector();
        var (traceParent, traceId, spanId) = CreateTraceParent();

        var handled = await ProduceAndHandleAsync(new Header("correlationId", Utf8(traceParent)));

        Assert.Equal(traceParent, handled.CorrelationId);
        Assert.NotNull(handled.Activity);
        Assert.Equal(traceId, handled.Activity.TraceId);
        Assert.Equal(spanId, handled.Activity.ParentSpanId);
        Assert.True(handled.Activity.HasRemoteParent);
    }

    [Fact]
    public async Task SubscribeAsync_WithDuplicateTraceParentHeaders_UsesLastHeaderAsync()
    {
        using var collector = new ActivityCollector();
        var (firstTraceParent, firstTraceId, _) = CreateTraceParent();
        var (lastTraceParent, lastTraceId, lastSpanId) = CreateTraceParent();

        var handled = await ProduceAndHandleAsync(
            new Header("traceparent", Utf8(firstTraceParent)),
            new Header("traceparent", Utf8(lastTraceParent)));

        Assert.NotNull(handled.Activity);
        Assert.NotEqual(firstTraceId, handled.Activity.TraceId);
        Assert.Equal(lastTraceId, handled.Activity.TraceId);
        Assert.Equal(lastSpanId, handled.Activity.ParentSpanId);
    }

    [Fact]
    public async Task SubscribeAsync_WithExactAndMixedCaseHeaders_PrefersExactCaseAsync()
    {
        using var collector = new ActivityCollector();
        var (exactTraceParent, exactTraceId, exactSpanId) = CreateTraceParent();
        var (mixedTraceParent, mixedTraceId, _) = CreateTraceParent();

        var handled = await ProduceAndHandleAsync(
            new Header("CorrelationId", Utf8("exact-correlation")),
            new Header("correlationid", Utf8("mixed-correlation")),
            new Header("traceparent", Utf8(exactTraceParent)),
            new Header("TraceParent", Utf8(mixedTraceParent)));

        Assert.Equal("exact-correlation", handled.CorrelationId);
        Assert.NotNull(handled.Activity);
        Assert.NotEqual(mixedTraceId, handled.Activity.TraceId);
        Assert.Equal(exactTraceId, handled.Activity.TraceId);
        Assert.Equal(exactSpanId, handled.Activity.ParentSpanId);
    }

    private async Task<HandledMessage> ProduceAndHandleAsync(params Header[] headers)
    {
        using var messageBus = GetMessageBus();
        Assert.NotNull(messageBus);

        try
        {
            var handled = new TaskCompletionSource<HandledMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            await messageBus.SubscribeAsync<IMessage<SimpleMessageA>>(msg =>
            {
                handled.TrySetResult(new HandledMessage(msg.CorrelationId, new Dictionary<string, string>(msg.Properties), Activity.Current));
            }, TestCancellationToken);

            await Task.Delay(500, TestCancellationToken);

            var allHeaders = new Headers { new Header("MessageType", Utf8(MessageTypeName)) };
            foreach (var header in headers)
                allHeaders.Add(header);

            using var producer = new ProducerBuilder<string, byte[]>(new ProducerConfig { BootstrapServers = "127.0.0.1:9092" }).Build();
            await producer.ProduceAsync(Topic, new Message<string, byte[]>
            {
                Key = null!,
                Value = DefaultSerializer.Instance.SerializeToBytes(new SimpleMessageA { Data = "Hello" }),
                Headers = allHeaders
            }, TestCancellationToken);

            return await handled.Task.WaitAsync(TimeSpan.FromSeconds(15), TestCancellationToken);
        }
        finally
        {
            await CleanupMessageBusAsync(messageBus);
        }
    }

    private static byte[] Utf8(string value) => Encoding.UTF8.GetBytes(value);
}
