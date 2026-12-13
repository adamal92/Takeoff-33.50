using LanguageExt;
using SozinComet.Services;

namespace SozinComet.Tests;

public sealed class FireControlServiceTests
{
    [Fact]
    public void SayHello_ReturnsSuccessfulEffect_WhenRun()
    {
        IFireControlService service = new FireControlService();

        Fin<Unit> result = service.SayHello("test operator").Run();

        Assert.True(result.IsSucc);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void SayHello_RejectsBlankName(string? name)
    {
        IFireControlService service = new FireControlService();

        Assert.ThrowsAny<ArgumentException>(() => service.SayHello(name!));
    }
}
