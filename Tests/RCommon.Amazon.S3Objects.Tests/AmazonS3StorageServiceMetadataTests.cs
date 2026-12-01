using Amazon.S3;
using Amazon.S3.Model;
using AwesomeAssertions;
using Moq;
using Xunit;

namespace RCommon.Amazon.S3Objects.Tests;

public class AmazonS3StorageServiceMetadataTests
{
    [Fact]
    public async Task GetPropertiesAsync_ReturnsMetadataKeysWithoutTheS3HeaderPrefix()
    {
        var response = new GetObjectMetadataResponse();
        response.Metadata["env"] = "test";
        response.Metadata["x-amz-meta-owner"] = "ada";

        var client = new Mock<IAmazonS3>();
        client.Setup(c => c.GetObjectMetadataAsync("bucket", "key", It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var service = new AmazonS3StorageService(client.Object);

        var props = await service.GetPropertiesAsync("bucket", "key");

        props.Metadata.Should().BeEquivalentTo(new Dictionary<string, string>
        {
            ["env"] = "test",
            ["owner"] = "ada"
        });
    }
}
