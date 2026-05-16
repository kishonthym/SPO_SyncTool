namespace SPO_Sync_Tool.IntegrationTests;

/// <summary>
/// Marks all SharePoint integration tests as a single xUnit collection,
/// ensuring the <see cref="SharePointFixture"/> is created once and shared
/// across all test classes that carry <c>[Collection("SharePoint")]</c>.
/// </summary>
[CollectionDefinition("SharePoint")]
public sealed class SharePointCollection : ICollectionFixture<SharePointFixture> { }
