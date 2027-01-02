![.NET Core Build and Test](https://github.com/Cingulara/openrmf-api-controls/workflows/.NET%20Core%20Build%20and%20Test/badge.svg)

# openrmf-api-controls
This is the OpenRMF Controls API that references [this](https://nvd.nist.gov/800-53/Rev4) list of 
NIST controls but in an API that can match the CCI to NIST XML from DISA.

* GET / to get all Control Records
* GET /majorcontrols return a list of all Major Controls at a top level
* GET /{term} to get a particular Control Record
* /swagger/ gives you the API structure

## Making your local Docker image
make docker
make dockerhub

## Moq with xUnit
* dotnet add reference ..\path-to-file\xxxxx.csproj

## Testing
Run `dotnet test tests/openrmf-api-controls-tests.csproj`. NATS integration tests require an isolated NATS server; set `NATS_TEST_SERVER_URL` to its URL to run them. They are skipped when the variable is unset.

### How to run NATS
* docker run --rm --name nats-main -p 4222:4222 -p 6222:6222 -p 8222:8222 nats
* this is the default and lets you run a NATS server version 1.2.0 (as of 8/2018)
* just runs in memory and no streaming (that is separate)

## .NET 10
Need to at a minimum use the `mcr.microsoft.com/dotnet/sdk:10.0` image to run this.