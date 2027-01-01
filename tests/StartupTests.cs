// Copyright (c) Cingulara LLC 2025 and Tutela LLC 2025. All rights reserved.
// Licensed under the GNU GENERAL PUBLIC LICENSE Version 3, 29 June 2007 license.

using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using openrmf_api_controls;
using Xunit;

namespace tests
{
    public class StartupTests
    {
        [Fact]
        public async Task SwaggerDocument_IsGenerated()
        {
            var originalAuthority = Environment.GetEnvironmentVariable("JWTAUTHORITY");
            try
            {
                Environment.SetEnvironmentVariable("JWTAUTHORITY", "http://localhost");
                using var host = await new HostBuilder()
                    .ConfigureWebHost(web => web.UseTestServer().UseStartup<Startup>())
                    .StartAsync(TestContext.Current.CancellationToken);
                using var client = host.GetTestClient();
                using var response = await client.GetAsync("/swagger/v1/swagger.json", TestContext.Current.CancellationToken);
                response.EnsureSuccessStatusCode();
                using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
                Assert.Equal("OpenRMF Controls API", document.RootElement.GetProperty("info").GetProperty("title").GetString());
                Assert.True(document.RootElement.GetProperty("paths").TryGetProperty("/majorcontrols", out _));
            }
            finally
            {
                Environment.SetEnvironmentVariable("JWTAUTHORITY", originalAuthority);
            }
        }
    }
}
