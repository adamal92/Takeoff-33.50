using LanguageExt;
using MetalAbs.SharedServices;
using SozinComet.Services;

namespace SozinComet.Tests;

public sealed class FireControlServiceTests
{
    [Fact]
    public void SayHello_InvokesSharedSayService_WhenEffectRuns()
    {
        var sayService = new StubSayService();
        IFireControlService service = new FireControlService(sayService);
        var effect = service.SayHello("test operator");

        Assert.Equal(0, sayService.CallCount);

        Fin<Unit> result = effect.Run();

        Assert.True(result.IsSucc);
        Assert.Equal(1, sayService.CallCount);
        Assert.Equal("test operator", sayService.LastName);
    }

    [Fact]
    public void SayHello_UsesFireControlImplementation()
    {
        IFireControlService service = new FireControlService(new FireControl.SayService());

        Fin<Unit> result = service.SayHello("F# implementation").Run();

        Assert.True(result.IsSucc);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void SayHello_RejectsBlankName(string? name)
    {
        IFireControlService service = new FireControlService(new StubSayService());

        Assert.ThrowsAny<ArgumentException>(() => service.SayHello(name!));
    }

    private sealed class StubSayService : ISayService
    {
        public int CallCount { get; private set; }

        public string? LastName { get; private set; }

        public void Hello(string name)
        {
            CallCount++;
            LastName = name;
        }
    }
}
