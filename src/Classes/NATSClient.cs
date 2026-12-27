// Copyright (c) Cingulara LLC 2025 and Tutela LLC 2025. All rights reserved.
// Licensed under the GNU GENERAL PUBLIC LICENSE Version 3, 29 June 2007 license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NATS.Client.Core;
using NATS.Net;
using openrmf_api_controls.Models;
using Newtonsoft.Json;
using NLog;

namespace openrmf_api_controls.Classes
{
    public static class NATSClient
    {
        private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

        #region NATS Setup
        // add the options for the server, reconnecting, and the handler events
        public static NatsOpts GetNATSOptions()
        {
            var opts = new NatsOpts
            {
                Url = Environment.GetEnvironmentVariable("NATSSERVERURL"),
                // Keep trying to reconnect forever
                MaxReconnectRetry = -1,
                // Wait 2 seconds between reconnect attempts
                ReconnectWaitMax = TimeSpan.FromSeconds(2),
                RequestTimeout = RequestTimeout,
                Name = "openrmf-api-controls"
            };

            return opts;
        }

        public static NatsClient GetNATSClient() {
            NatsClient natsClient = new NatsClient(GetNATSOptions());
            var connection = natsClient.Connection;
            var hasConnected = 0;
            var logger = LogManager.GetLogger("openrmf_api_controls");

            connection.ServerError += (sender, args) =>
            {
                logger.Error("NATS server error: {0}", args.Error);
                return ValueTask.CompletedTask;
            };

            connection.ConnectionOpened += (sender, args) =>
            {
                var eventName = Interlocked.Exchange(ref hasConnected, 1) == 0
                    ? "Connection opened"
                    : "Connection reconnected";
                logger.Info("NATS {0}: {1}", eventName, args);
                return ValueTask.CompletedTask;
            };

            connection.ConnectionDisconnected += (sender, args) =>
            {
                logger.Info("NATS connection disconnected: {0}", args);
                return ValueTask.CompletedTask;
            };

            connection.ReconnectFailed += (sender, args) =>
            {
                logger.Warn("NATS reconnect attempt failed: {0}", args);
                return ValueTask.CompletedTask;
            };
            return natsClient;
        }
        #endregion

        /// <summary>
        /// Return a list of controls based on filter and PII
        /// </summary>
        /// <param name="impactlevel">The impact level of the controls to return.</param>
        /// <param name="pii">Boolean to return the PII elements or not.</param>
        /// <returns></returns>
        public static async Task<List<ControlSet>> GetControlRecords(string impactlevel, bool pii){
            Filter controlFilter = new Filter() {impactLevel = impactlevel, pii = pii};
            string response = await RequestAsync("openrmf.controls", JsonConvert.SerializeObject(controlFilter));
            return JsonConvert.DeserializeObject<List<ControlSet>>(Compression.DecompressString(response));
        }


        /// <summary>
        /// Return a control based on the search term sent
        /// </summary>
        /// <param name="term">The control title or search to get a control record back.</param>
        /// <returns></returns>
        public static async Task<ControlSet> GetControlRecord(string term){
            string response = await RequestAsync("openrmf.controls.search", term);
            return JsonConvert.DeserializeObject<ControlSet>(Compression.DecompressString(response));
        }

        private static async Task<string> RequestAsync(string subject, string data)
        {
            await using var client = GetNATSClient();
            using var timeout = new CancellationTokenSource(RequestTimeout);
            var reply = await client.RequestAsync<string, string>(subject, data, cancellationToken: timeout.Token);
            reply.EnsureSuccess();
            return reply.Data ?? throw new InvalidOperationException($"NATS request to {subject} returned no data.");
        }
    }
}