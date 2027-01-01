// Copyright (c) Cingulara LLC 2025 and Tutela LLC 2025. All rights reserved.
// Licensed under the GNU GENERAL PUBLIC LICENSE Version 3, 29 June 2007 license.

using System.Text;
using System.Diagnostics;
using NATS.Client.Core;
using NATS.Net;
using Newtonsoft.Json.Linq;
using openrmf_api_controls.Classes;
using Xunit;

namespace tests.Classes
{
    [Collection("NATS environment")]
    public class NATSIntegrationTests : IDisposable
    {
        private readonly string? _originalUrl = Environment.GetEnvironmentVariable("NATSSERVERURL");

        public void Dispose() => Environment.SetEnvironmentVariable("NATSSERVERURL", _originalUrl);

        private static string ConfigureServer()
        {
            string? url = Environment.GetEnvironmentVariable("NATS_TEST_SERVER_URL");
            Assert.SkipWhen(string.IsNullOrEmpty(url), "Set NATS_TEST_SERVER_URL to an isolated NATS server.");
            Environment.SetEnvironmentVariable("NATSSERVERURL", url);
            return url!;
        }

        [Fact]
        public async Task GetControlRecords_UsesExistingWireFormat()
        {
            var url = ConfigureServer();
            await using var responder = new NatsClient(new NatsOpts { Url = url });
            await using var subscription = await responder.Connection.SubscribeCoreAsync<byte[]>("openrmf.controls", cancellationToken: TestContext.Current.CancellationToken);
            await responder.PingAsync(TestContext.Current.CancellationToken);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

            var request = NATSClient.GetControlRecords("high", true);
            var message = await subscription.Msgs.ReadAsync(timeout.Token);
            var filter = JObject.Parse(Encoding.UTF8.GetString(message.Data!));
            Assert.Equal("high", (string?)filter["impactLevel"]);
            Assert.True((bool?)filter["pii"]);
            await message.ReplyAsync(Encoding.UTF8.GetBytes(Compression.CompressString("[{\"number\":\"AC-1\",\"title\":\"Policy\"}]")), cancellationToken: TestContext.Current.CancellationToken);

            var records = await request;
            Assert.Equal("AC-1", Assert.Single(records).number);
        }

        [Fact]
        public async Task GetControlRecord_UsesExistingWireFormat()
        {
            var url = ConfigureServer();
            await using var responder = new NatsClient(new NatsOpts { Url = url });
            await using var subscription = await responder.Connection.SubscribeCoreAsync<byte[]>("openrmf.controls.search", cancellationToken: TestContext.Current.CancellationToken);
            await responder.PingAsync(TestContext.Current.CancellationToken);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

            var request = NATSClient.GetControlRecord("AC-1");
            var message = await subscription.Msgs.ReadAsync(timeout.Token);
            Assert.Equal("AC-1", Encoding.UTF8.GetString(message.Data!));
            await message.ReplyAsync(Encoding.UTF8.GetBytes(Compression.CompressString("{\"number\":\"AC-1\",\"title\":\"Policy\"}")), cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal("Policy", (await request).title);
        }

        [Fact]
        public async Task RequestWithoutResponder_Throws()
        {
            ConfigureServer();
            await Assert.ThrowsAsync<NatsNoRespondersException>(() => NATSClient.GetControlRecord("AC-1"));
        }

        [Fact]
        public async Task RequestWithoutReply_TimesOut()
        {
            var url = ConfigureServer();
            await using var responder = new NatsClient(new NatsOpts { Url = url });
            await using var subscription = await responder.Connection.SubscribeCoreAsync<byte[]>(
                "openrmf.controls.search", cancellationToken: TestContext.Current.CancellationToken);
            await responder.PingAsync(TestContext.Current.CancellationToken);

            var elapsed = Stopwatch.StartNew();
            await Assert.ThrowsAnyAsync<Exception>(() => NATSClient.GetControlRecord("AC-1"));
            Assert.InRange(elapsed.Elapsed, TimeSpan.FromSeconds(9), TimeSpan.FromSeconds(15));
        }
    }
}
