using FireControl;
using LanguageExt;

namespace SozinComet.Services;

public sealed class FireControlService : IFireControlService
{
    public Eff<Unit> SayHello(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return Prelude.Eff<Unit>(() =>
        {
            Say.hello(name);
            return Unit.Default;
        });
    }
}
