# Instance Metadata Provider

A .NET library that provides a clean abstraction for retrieving **AWS EC2 Instance Metadata (IMDS)**.
Supports both **IMDSv1** and **IMDSv2** (token-based) and exposes a high-level API for fetching metadata trees or specific paths as JSON.

---

## Features

- IMDSv2 support with automatic fallback to IMDSv1
- `IInstanceMetadataProvider` abstraction for DI
- Recursive crawling of metadata directories
- JSON-aware parsing of leaf values
- Unit tests + E2E tests against `amazon-ec2-metadata-mock`


---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Docker](https://docs.docker.com/get-docker/)

---

## Quick Start

Start the mock:

```
docker pull public.ecr.aws/aws-ec2/amazon-ec2-metadata-mock:v1.13.0
docker run -it --rm -p 1338:1338 public.ecr.aws/aws-ec2/amazon-ec2-metadata-mock:v1.13.0
```

Point the library at the mock:

```bash
export AWS_EC2_METADATA_SERVICE_ENDPOINT="http://localhost:1338"
```

> If the env var is not set, the library defaults to the real EC2 endpoint `http://169.254.169.254`.

---

## Example Usage

```csharp
var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddInstanceMetadataProvider(options =>
{
    options.ImdsBaseUrl = Environment.GetEnvironmentVariable("AWS_EC2_METADATA_SERVICE_ENDPOINT") ?? "http://169.254.169.254";
    options.Root = "/latest";
    options.Timeout = TimeSpan.FromSeconds(2);
});

var host = builder.Build();
var provider = host.Services.GetRequiredService<IInstanceMetadataProvider>();

var fullMetadata = await provider.GetAllAsync();
Console.WriteLine(fullMetadata);
```

---

## Running Tests

### Unit Tests

```bash
dotnet test InstanceMetadataProvider.UnitTests
```

### End-to-End Tests

Requires the mock running (via docker-compose above). The E2E suite probes the mock before running.

```bash
export AWS_EC2_METADATA_SERVICE_ENDPOINT="http://localhost:1338"
dotnet test InstanceMetadataProvider.E2eTests
```

---

## Configuration

| Property       | Default                  | Description                       |
|----------------|--------------------------|-----------------------------------|
| `ImdsBaseUrl`  | `http://169.254.169.254` | Base URL for IMDS / mock service  |
| `Root`         | `/latest`                | IMDS root path                    |
| `Timeout`      | `00:00:02`               | HttpClient timeout                |

---

## References

- [AWS EC2 Instance Metadata](https://docs.aws.amazon.com/AWSEC2/latest/UserGuide/ec2-instance-metadata.html)
- [amazon-ec2-metadata-mock](https://github.com/aws/amazon-ec2-metadata-mock)

