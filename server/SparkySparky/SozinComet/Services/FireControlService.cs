using LanguageExt;
using MetalAbs.SharedServices;

namespace SozinComet.Services;

public sealed class FireControlService : IFireControlService
{
    private readonly ISayService sayService;

    public FireControlService(ISayService sayService)
    {
        this.sayService = sayService ?? throw new ArgumentNullException(nameof(sayService));
    }

    public Eff<Unit> SayHello(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return Prelude.Eff<Unit>(() =>
        {
            sayService.Hello(name);
            return Unit.Default;
        });
    }
}
