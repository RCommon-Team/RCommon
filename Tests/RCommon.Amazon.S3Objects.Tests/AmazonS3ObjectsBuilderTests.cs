using Amazon.Runtime;
using Amazon.S3;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RCommon.Amazon.S3Objects;
using RCommon.Blobs;
using System.Reflection;
using Xunit;

namespace RCommon.Amazon.S3Objects.Tests;

public class AmazonS3ObjectsBuilderTests
{
    [Fact]
    public void AddBlobStore_WithExplicitCredentials_RegistersFactoryDelegate()
    {
        // Arrange
        var services = new ServiceCollection();
        var builder = new RCommonBuilder(services);

        // Act
        builder.WithBlobStorage<AmazonS3ObjectsBuilder>(blob =>
        {
            blob.AddBlobStore("test", options =>
            {
                options.AccessKeyId = "test";
                options.SecretAccessKey = "test";
                options.Region = "us-east-1";
            });
        });
        var provider = services.BuildServiceProvider();

        // Assert
        var factoryOptions = provider.GetRequiredService<IOptions<BlobStoreFactoryOptions>>();
        factoryOptions.Value.Stores.Should().ContainKey("test");
    }

    [Fact]
    public void AddBlobStore_WithDefaultCredentialChain_RegistersFactoryDelegate()
    {
        // Arrange
        var services = new ServiceCollection();
        var builder = new RCommonBuilder(services);

        // Act
        builder.WithBlobStorage<AmazonS3ObjectsBuilder>(blob =>
        {
            blob.AddBlobStore("default", options =>
            {
                options.ServiceUrl = "http://localhost:4566";
                options.ForcePathStyle = true;
            });
        });
        var provider = services.BuildServiceProvider();

        // Assert
        var factoryOptions = provider.GetRequiredService<IOptions<BlobStoreFactoryOptions>>();
        factoryOptions.Value.Stores.Should().ContainKey("default");
    }

    [Fact]
    public void AddBlobStore_MultipleStores_RegistersBothDelegates()
    {
        // Arrange
        var services = new ServiceCollection();
        var builder = new RCommonBuilder(services);

        // Act
        builder.WithBlobStorage<AmazonS3ObjectsBuilder>(blob =>
        {
            blob.AddBlobStore("primary", o => { o.Region = "us-east-1"; });
            blob.AddBlobStore("archive", o => { o.Region = "eu-west-1"; });
        });
        var provider = services.BuildServiceProvider();

        // Assert
        var factoryOptions = provider.GetRequiredService<IOptions<BlobStoreFactoryOptions>>();
        factoryOptions.Value.Stores.Should().ContainKey("primary").And.ContainKey("archive");
    }

    [Fact]
    public void AddBlobStore_WithServiceUrl_SendsChecksumsOnlyWhenRequired()
    {
        // AWSSDK.S3 4 sends and validates checksums by default, which S3-compatible stores
        // behind a custom ServiceUrl may reject. Keep the 3.x behavior for those stores.
        var config = CreateClientConfig(o =>
        {
            o.AccessKeyId = "test";
            o.SecretAccessKey = "test";
            o.ServiceUrl = "http://localhost:9000";
            o.ForcePathStyle = true;
        });

        config.RequestChecksumCalculation.Should().Be(RequestChecksumCalculation.WHEN_REQUIRED);
        config.ResponseChecksumValidation.Should().Be(ResponseChecksumValidation.WHEN_REQUIRED);
    }

    [Fact]
    public void AddBlobStore_WithoutServiceUrl_KeepsSdkChecksumDefaults()
    {
        var config = CreateClientConfig(o =>
        {
            o.AccessKeyId = "test";
            o.SecretAccessKey = "test";
            o.Region = "us-east-1";
        });

        config.RequestChecksumCalculation.Should().Be(RequestChecksumCalculation.WHEN_SUPPORTED);
        config.ResponseChecksumValidation.Should().Be(ResponseChecksumValidation.WHEN_SUPPORTED);
    }

    private static IAmazonS3 CreateClient(Action<AmazonS3StoreOptions> configure)
    {
        var services = new ServiceCollection();
        new RCommonBuilder(services).WithBlobStorage<AmazonS3ObjectsBuilder>(blob =>
            blob.AddBlobStore("store", configure));
        var provider = services.BuildServiceProvider();

        var factory = provider.GetRequiredService<IOptions<BlobStoreFactoryOptions>>().Value.Stores["store"];
        var service = factory(provider);
        var field = typeof(AmazonS3StorageService).GetField("_client",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        return (IAmazonS3)field.GetValue(service)!;
    }

    private static IClientConfig CreateClientConfig(Action<AmazonS3StoreOptions> configure) =>
        CreateClient(configure).Config;
}
