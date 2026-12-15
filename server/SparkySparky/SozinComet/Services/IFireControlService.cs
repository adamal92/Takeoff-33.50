using LanguageExt;

namespace SozinComet.Services;

public interface IFireControlService
{
    Eff<Unit> SayHello(string name);
}
