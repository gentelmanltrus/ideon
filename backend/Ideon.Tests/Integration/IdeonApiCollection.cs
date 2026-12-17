using Microsoft.AspNetCore.Mvc.Testing;

namespace Ideon.Tests.Integration;

[CollectionDefinition("Ideon API", DisableParallelization = true)]
public sealed class IdeonApiCollection : ICollectionFixture<WebApplicationFactory<Program>>
{
}
