using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Foundatio.AsyncEx;
using Foundatio.Messaging;
using Foundatio.Tests.Extensions;
using Foundatio.Tests.Messaging;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Foundatio.Kafka.Tests.Messaging;

public class KafkaMessageBusTests : KafkaMessageBusTestBase
{
    public KafkaMessageBusTests(ITestOutputHelper output) : base(output) { }

    [Fact]
    public override Task CanUseMessageOptionsAsync()
    {
        return base.CanUseMessageOptionsAsync();
    }

    [Fact]
    public override Task CanSendMessageAsync()
    {
        return base.CanSendMessageAsync();
    }

    [Fact]
    public override Task CanHandleNullMessageAsync()
    {
        return base.CanHandleNullMessageAsync();
    }

    [Fact]
    public override Task CanSendDerivedMessageAsync()
    {
        return base.CanSendDerivedMessageAsync();
    }

    [Fact]
    public override Task CanSendDelayedMessageAsync()
    {
        return base.CanSendDelayedMessageAsync();
    }

    [Fact]
    public override Task CanSendMappedMessageAsync()
    {
        return base.CanSendMappedMessageAsync();
    }

    [Fact]
    public override Task WillReceiveDerivedMessageTypesAsync()
    {
        return base.WillReceiveDerivedMessageTypesAsync();
    }

    [Fact]
    public override Task CanSubscribeToAllMessageTypesAsync()
    {
        return base.CanSubscribeToAllMessageTypesAsync();
    }

    [Fact]
    public override Task CanSubscribeToRawMessagesAsync()
    {
        return base.CanSubscribeToRawMessagesAsync();
    }

    [Fact]
    public override Task CanTolerateSubscriberFailureAsync()
    {
        return base.CanTolerateSubscriberFailureAsync();
    }

    [Fact]
    public override Task CanSendMessageToMultipleSubscribersAsync()
    {
        return base.CanSendMessageToMultipleSubscribersAsync();
    }

    [Fact]
    public override Task CanSubscribeConcurrentlyAsync()
    {
        return base.CanSubscribeConcurrentlyAsync();
    }

    [Fact]
    public override Task WillOnlyReceiveSubscribedMessageTypeAsync()
    {
        return base.WillOnlyReceiveSubscribedMessageTypeAsync();
    }

    [Fact]
    public override Task CanCancelSubscriptionAsync()
    {
        return base.CanCancelSubscriptionAsync();
    }

    [Fact(Skip = "Kafka is a durable log; pre-subscribe messages are retained. See CanPersistAndNotLoseMessages.")]
    public override Task WontKeepMessagesWithNoSubscribersAsync()
    {
        return base.WontKeepMessagesWithNoSubscribersAsync();
    }

    [Fact]
    public override Task CanDisposeWithNoSubscribersOrPublishersAsync()
    {
        return base.CanDisposeWithNoSubscribersOrPublishersAsync();
    }

    [Fact]
    public override Task CanHandlePoisonedMessageAsync()
    {
        return base.CanHandlePoisonedMessageAsync();
    }

    [Fact]
    public override Task DisposeAsync_CalledMultipleTimes_IsIdempotentAsync()
    {
        return base.DisposeAsync_CalledMultipleTimes_IsIdempotentAsync();
    }

    [Fact]
    public override Task DisposeAsync_WhilePublishing_CompletesWithoutDeadlockAsync()
    {
        return base.DisposeAsync_WhilePublishing_CompletesWithoutDeadlockAsync();
    }

    [Fact]
    public override Task DisposeAsync_WithNoSubscribersOrPublishers_CompletesWithoutExceptionAsync()
    {
        return base.DisposeAsync_WithNoSubscribersOrPublishers_CompletesWithoutExceptionAsync();
    }

    [Fact]
    public override Task PublishAsync_AfterDispose_ThrowsMessageBusExceptionAsync()
    {
        return base.PublishAsync_AfterDispose_ThrowsMessageBusExceptionAsync();
    }

    [Fact]
    public override Task PublishAsync_WithCancellation_ThrowsOperationCanceledExceptionAsync()
    {
        return base.PublishAsync_WithCancellation_ThrowsOperationCanceledExceptionAsync();
    }

    [Fact]
    public override Task PublishAsync_WithDeliveryDelayExtension_DelaysDeliveryAsync()
    {
        return base.PublishAsync_WithDeliveryDelayExtension_DelaysDeliveryAsync();
    }

    [Fact]
    public override Task PublishAsync_WithDelayedMessageAndDisposeBeforeDelivery_DiscardsMessageAsync()
    {
        return base.PublishAsync_WithDelayedMessageAndDisposeBeforeDelivery_DiscardsMessageAsync();
    }

    [Fact]
    public override Task PublishAsync_WithSerializationFailure_ThrowsSerializerExceptionAsync()
    {
        return base.PublishAsync_WithSerializationFailure_ThrowsSerializerExceptionAsync();
    }

    [Fact]
    public override Task PublishAsync_WithUniqueId_PropagatesUniqueIdToSubscriberAsync()
    {
        return base.PublishAsync_WithUniqueId_PropagatesUniqueIdToSubscriberAsync();
    }

    [Fact]
    public override Task SubscribeAsync_AfterDispose_ThrowsMessageBusExceptionAsync()
    {
        return base.SubscribeAsync_AfterDispose_ThrowsMessageBusExceptionAsync();
    }

    [Fact]
    public override Task SubscribeAsync_CancelledToken_DoesNotTearDownInfrastructureAsync()
    {
        return base.SubscribeAsync_CancelledToken_DoesNotTearDownInfrastructureAsync();
    }

    [Fact]
    public override Task SubscribeAsync_ToRawIMessage_CanAccessAllPropertiesAsync()
    {
        return base.SubscribeAsync_ToRawIMessage_CanAccessAllPropertiesAsync();
    }

    [Fact]
    public override Task SubscribeAsync_WithCancellation_ThrowsOperationCanceledExceptionAsync()
    {
        return base.SubscribeAsync_WithCancellation_ThrowsOperationCanceledExceptionAsync();
    }

    [Fact]
    public override Task SubscribeAsync_WithCancellationTokenHandler_ReceivesCancellationTokenAsync()
    {
        return base.SubscribeAsync_WithCancellationTokenHandler_ReceivesCancellationTokenAsync();
    }

    [Fact]
    public override Task SubscribeAsync_WithDeserializationFailure_SkipsMessageAsync()
    {
        return base.SubscribeAsync_WithDeserializationFailure_SkipsMessageAsync();
    }

    [Fact]
    public override Task SubscribeAsync_WithValidThenPoisonedMessage_DeliversOnlyValidMessageAsync()
    {
        return base.SubscribeAsync_WithValidThenPoisonedMessage_DeliversOnlyValidMessageAsync();
    }

    [Fact]
    public async Task CanPersistAndNotLoseMessages()
    {
        using var messageBus1 = GetMessageBus();
        Assert.NotNull(messageBus1);
        using var admin = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = "127.0.0.1:9092" }).Build();

        using var firstSubscription = CancellationTokenSource.CreateLinkedTokenSource(TestCancellationToken);
        var firstMessage = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        await messageBus1.SubscribeAsync<SimpleMessageA>(msg =>
        {
            firstMessage.TrySetResult(msg.Data);
        }, firstSubscription.Token);

        await messageBus1.PublishAsync(new SimpleMessageA { Data = "Audit message 1" }, cancellationToken: TestCancellationToken);
        Assert.Equal("Audit message 1", await firstMessage.Task.WaitAsync(TimeSpan.FromSeconds(5), TestCancellationToken));
        await firstSubscription.CancelAsync();

        await messageBus1.PublishAsync(new SimpleMessageA { Data = "Audit message 2" }, cancellationToken: TestCancellationToken);
        await WaitForEmptyConsumerGroupAsync(admin);

        using var secondSubscription = CancellationTokenSource.CreateLinkedTokenSource(TestCancellationToken);
        var secondMessage = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        await messageBus1.SubscribeAsync<SimpleMessageA>(msg =>
        {
            secondMessage.TrySetResult(msg.Data);
        }, secondSubscription.Token);
        Assert.Equal("Audit message 2", await secondMessage.Task.WaitAsync(TimeSpan.FromSeconds(5), TestCancellationToken));
        await secondSubscription.CancelAsync();

        await messageBus1.PublishAsync(new SimpleMessageA { Data = "Audit offline message 1" }, cancellationToken: TestCancellationToken);
        await messageBus1.PublishAsync(new SimpleMessageA { Data = "Audit offline message 2" }, cancellationToken: TestCancellationToken);
        await messageBus1.PublishAsync(new SimpleMessageA { Data = "Audit offline message 3" }, cancellationToken: TestCancellationToken);
        await WaitForEmptyConsumerGroupAsync(admin);

        messageBus1.Dispose();

        using var messageBus2 = GetMessageBus();
        Assert.NotNull(messageBus2);

        using var thirdSubscription = CancellationTokenSource.CreateLinkedTokenSource(TestCancellationToken);
        var received = new ConcurrentQueue<string?>();
        var countdownEvent = new AsyncCountdownEvent(4);
        await messageBus2.SubscribeAsync<SimpleMessageA>(msg =>
        {
            received.Enqueue(msg.Data);
            countdownEvent.Signal();
        }, thirdSubscription.Token);
        await messageBus2.PublishAsync(new SimpleMessageA { Data = "Another audit message 4" }, cancellationToken: TestCancellationToken);
        await countdownEvent.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(new[] { "Audit offline message 1", "Audit offline message 2", "Audit offline message 3", "Another audit message 4" }, received.ToArray());

        await CleanupMessageBusAsync(messageBus2);
    }

    [Fact]
    public async Task SubscribeAsync_WithSecondSubscriberDuringResume_LeavesGroupOncePerIdlePeriodAsync()
    {
        // Arrange
        Log.SetLogLevel<KafkaMessageBus>(LogLevel.Debug);
        using var messageBus = GetMessageBus();
        Assert.NotNull(messageBus);
        using var admin = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = "127.0.0.1:9092" }).Build();

        using var firstSubscription = CancellationTokenSource.CreateLinkedTokenSource(TestCancellationToken);
        var firstMessage = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        await messageBus.SubscribeAsync<SimpleMessageA>(msg =>
        {
            firstMessage.TrySetResult(msg.Data);
        }, firstSubscription.Token);

        await messageBus.PublishAsync(new SimpleMessageA { Data = "Audit message 1" }, cancellationToken: TestCancellationToken);
        Assert.Equal("Audit message 1", await firstMessage.Task.WaitAsync(TimeSpan.FromSeconds(5), TestCancellationToken));
        await firstSubscription.CancelAsync();

        await messageBus.PublishAsync(new SimpleMessageA { Data = "Audit message 2" }, cancellationToken: TestCancellationToken);
        await WaitForEmptyConsumerGroupAsync(admin);

        // Act
        using var resumedSubscriptions = CancellationTokenSource.CreateLinkedTokenSource(TestCancellationToken);
        var received = new ConcurrentQueue<string?>();
        var countdownEvent = new AsyncCountdownEvent(2);
        var resumingSubscriber = messageBus.SubscribeAsync<SimpleMessageA>(msg =>
        {
            received.Enqueue(msg.Data);
            countdownEvent.Signal();
        }, resumedSubscriptions.Token);
        Assert.False(resumingSubscriber.IsCompleted);
        await messageBus.SubscribeAsync<SimpleMessageA>(msg =>
        {
            received.Enqueue(msg.Data);
            countdownEvent.Signal();
        }, resumedSubscriptions.Token);
        await resumingSubscriber;
        await countdownEvent.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.Equal(new[] { "Audit message 2", "Audit message 2" }, received.ToArray());

        // Act
        await resumedSubscriptions.CancelAsync();
        await messageBus.PublishAsync(new SimpleMessageA { Data = "Audit message 3" }, cancellationToken: TestCancellationToken);
        await WaitForEmptyConsumerGroupAsync(admin);

        // Assert
        for (int poll = 0; poll < 20; poll++)
        {
            await Task.Delay(50, TestCancellationToken);
            Assert.Equal(ConsumerGroupState.Empty, await GetConsumerGroupStateAsync(admin));
        }

        Assert.Equal(2, Log.LogEntries.Count(e => e.Message.Contains("leaving the consumer group")));

        await CleanupMessageBusAsync(messageBus);
    }

    [Fact]
    public async Task SubscribeAsync_WhenCancelledBeforeConsumerIsReady_CompletesAsync()
    {
        // Arrange
        using var messageBus = GetMessageBus();
        Assert.NotNull(messageBus);

        // Act
        using var subscription = CancellationTokenSource.CreateLinkedTokenSource(TestCancellationToken);
        var subscribe = messageBus.SubscribeAsync<SimpleMessageA>(_ => { }, subscription.Token);
        await subscription.CancelAsync();

        // Assert
        await subscribe.WaitAsync(TimeSpan.FromSeconds(10), TestCancellationToken);

        await CleanupMessageBusAsync(messageBus);
    }

    [Fact]
    public async Task CanReceiveMessagesWithPartitionEofEnabled_WhenPartitionReachesEof_DoesNotLogErrorsAsync()
    {
        // Arrange
        using var messageBus = new KafkaMessageBus(o => o
            .BootstrapServers("127.0.0.1:9092")
            .Topic(Topic)
            .TopicReplicationFactor(1)
            .TopicNumberOfPartitions(1)
            .GroupId(GroupId)
            .AllowAutoCreateTopics(true)
            .EnablePartitionEof(true)
            .LoggerFactory(Log)
        );

        var countdownEvent = new AsyncCountdownEvent(1);
        await messageBus.SubscribeAsync<SimpleMessageA>(msg =>
        {
            _logger.LogInformation("Got message: {Message}", msg.Data);
            countdownEvent.Signal();
        }, TestCancellationToken);

        // Act
        await messageBus.PublishAsync(new SimpleMessageA { Data = "Hello" }, cancellationToken: TestCancellationToken);
        await countdownEvent.WaitAsync(TimeSpan.FromSeconds(5));

        // Give the consumer time to reach end of partition after the message is consumed
        await Task.Delay(TimeSpan.FromSeconds(1), TestCancellationToken);

        // Assert
        Assert.Equal(0, countdownEvent.CurrentCount);
        var errorEntries = Log.LogEntries.Where(e => e.LogLevel == LogLevel.Error).ToList();
        Assert.Empty(errorEntries);

        await CleanupMessageBusAsync(messageBus);
    }

    private async Task WaitForEmptyConsumerGroupAsync(IAdminClient admin)
    {
        var timeout = Stopwatch.StartNew();
        ConsumerGroupState state;
        do
        {
            state = await GetConsumerGroupStateAsync(admin);
            if (state is ConsumerGroupState.Empty)
                return;

            await Task.Delay(50, TestCancellationToken);
        } while (timeout.Elapsed < TimeSpan.FromSeconds(5));

        Assert.Equal(ConsumerGroupState.Empty, state);
    }

    private async Task<ConsumerGroupState> GetConsumerGroupStateAsync(IAdminClient admin)
    {
        var result = await admin.DescribeConsumerGroupsAsync([GroupId], new DescribeConsumerGroupsOptions { RequestTimeout = TimeSpan.FromSeconds(2) }).WaitAsync(TestCancellationToken);
        return Assert.Single(result.ConsumerGroupDescriptions).State;
    }
}
