using System.Diagnostics.Metrics;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using backend.DataStructures;
using backend.Interfaces;
using backend.Models;
using backend.Monitoring;
using Moq;
using nivra.api.Tests.Integration;

namespace nivra.api.Tests.Monitoring;

public class MonitoringTests
{
    [Fact]
    public async Task HealthLive_ReturnsHealthyJson()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Healthy", document.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task HealthReady_ReturnsHealthyWithDatabaseCheck()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Healthy", document.RootElement.GetProperty("status").GetString());

        var checks = document.RootElement.GetProperty("checks");
        Assert.Equal(JsonValueKind.Array, checks.ValueKind);
        Assert.Contains(
            checks.EnumerateArray(),
            check =>
                check.TryGetProperty("name", out var name) &&
                name.GetString() == "database");
    }

    [Fact]
    public async Task MetricsEndpoint_ExposesMonitoringInstruments()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateClient();

        using var healthResponse = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, healthResponse.StatusCode);

        using var response = await client.GetAsync("/metrics");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var mediaType = response.Content.Headers.ContentType?.MediaType;
        Assert.NotNull(mediaType);
        Assert.StartsWith("text/plain", mediaType);

        var metrics = await response.Content.ReadAsStringAsync();
        Assert.Contains("nivra_process_memory_working_set_bytes", metrics);
        Assert.Contains("nivra_database_connected", metrics);
        Assert.Contains("chat_messages_queue_depth", metrics);
        Assert.Contains("http_server_request_duration_seconds_count", metrics);
    }

    [Fact]
    public async Task MetricsEndpoint_IncrementsChatMessagesSent_WhenMessageIsPosted()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateClient();

        using var postResponse = await client.PostAsJsonAsync(
            "/api/Chat/SendMessage",
            new { message = "monitoring test", userId = 1 });

        Assert.Equal(HttpStatusCode.Accepted, postResponse.StatusCode);

        using var metricsResponse = await client.GetAsync("/metrics");
        Assert.Equal(HttpStatusCode.OK, metricsResponse.StatusCode);
        var metrics = await metricsResponse.Content.ReadAsStringAsync();

        Assert.Contains("chat_messages_sent_total", metrics);
        var sentValue = ReadPrometheusSample(metrics, "chat_messages_sent_total");
        Assert.NotNull(sentValue);
        Assert.True(sentValue >= 1, $"Expected chat_messages_sent_total >= 1, got {sentValue}.");
    }

    [Fact]
    public async Task BackgroundTaskQueue_PendingCountTracksEnqueuedAndDequeuedMessages()
    {
        IBackgroundTaskQueue queue = new BackgroundTaskQueue();
        await queue.EnqueueAsync(new Chat { Id = 10, Message = "first", UserId = 1 });
        await queue.EnqueueAsync(new Chat { Id = 11, Message = "second", UserId = 1 });

        Assert.Equal(2, queue.PendingCount);

        Assert.True(queue.TryDequeue(out var dequeued));
        Assert.NotNull(dequeued);
        Assert.Equal(10, dequeued.Id);
        Assert.Equal(1, queue.PendingCount);
    }

    [Fact]
    public async Task MessageMetrics_RecordsSentProcessedFailedAndQueueDepth()
    {
        var queue = new BackgroundTaskQueue();
        using var meter = new Meter(MessageMetrics.MeterName);
        var meterFactory = new Mock<IMeterFactory>();
        meterFactory
            .Setup(factory => factory.Create(It.IsAny<MeterOptions>()))
            .Returns(meter);

        var measurements = new Dictionary<string, List<double>>();
        void Record(string instrumentName, double value)
        {
            lock (measurements)
            {
                if (!measurements.TryGetValue(instrumentName, out var values))
                {
                    values = [];
                    measurements[instrumentName] = values;
                }

                values.Add(value);
            }
        }

        double[] Snapshot(string instrumentName)
        {
            lock (measurements)
            {
                return measurements.TryGetValue(instrumentName, out var values)
                    ? values.ToArray()
                    : [];
            }
        }

        var metrics = new MessageMetrics(meterFactory.Object, queue);

        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, meterListener) =>
        {
            if (ReferenceEquals(instrument.Meter, meter))
            {
                meterListener.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>(
            (instrument, value, _, _) => Record(instrument.Name, value));
        listener.SetMeasurementEventCallback<int>(
            (instrument, value, _, _) => Record(instrument.Name, value));
        listener.SetMeasurementEventCallback<double>(
            (instrument, value, _, _) => Record(instrument.Name, value));
        listener.SetMeasurementEventCallback<float>(
            (instrument, value, _, _) => Record(instrument.Name, value));
        listener.Start();

        metrics.MessageSent();
        metrics.MessageProcessed(TimeSpan.FromMilliseconds(250));
        metrics.MessageFailed(TimeSpan.FromMilliseconds(100));
        await queue.EnqueueAsync(new Chat { Id = 1, Message = "queued", UserId = 1 });
        listener.RecordObservableInstruments();

        Assert.Equal(1, Assert.Single(Snapshot("chat.messages.sent")));
        Assert.Equal(1, Assert.Single(Snapshot("chat.messages.processed")));
        Assert.Equal(1, Assert.Single(Snapshot("chat.messages.failed")));

        var durations = Snapshot("chat.messages.processing.duration.seconds");
        Assert.Contains(durations, duration => Math.Abs(duration - 0.25) < 0.001);
        Assert.Contains(durations, duration => Math.Abs(duration - 0.10) < 0.001);

        var queueDepth = Snapshot("chat.messages.queue.depth");
        Assert.Equal(1d, Assert.Single(queueDepth));
    }

    private static double? ReadPrometheusSample(string metrics, string metricName)
    {
        var pattern = $@"(?m)^{Regex.Escape(metricName)}(?:\{{[^}}]*\}})?\s+([^\s]+)";
        var match = Regex.Match(metrics, pattern);
        if (!match.Success)
        {
            return null;
        }

        return double.TryParse(
            match.Groups[1].Value,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out var value)
            ? value
            : null;
    }
}
