using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace SipatOnline.IntegrationTests.Support;

/// <summary>
/// The settings the host refused, kept where every option is checked. The host starts on a thread of its own: when it is refused
/// before the test gets hold of it, the test sees only a host already disposed, without the reason.
/// </summary>
internal sealed class RefusedOptions
{
    public OptionsValidationException? Refusal { get; private set; }

    public void Attach(IServiceCollection services)
    {
        services.AddSingleton(this);
        services.AddTransient(typeof(IOptionsFactory<>), typeof(Factory<>));
    }

    private sealed class Factory<TOptions>(
        RefusedOptions refused,
        IEnumerable<IConfigureOptions<TOptions>> setups,
        IEnumerable<IPostConfigureOptions<TOptions>> postSetups,
        IEnumerable<IValidateOptions<TOptions>> validations) : IOptionsFactory<TOptions>
        where TOptions : class
    {
        private readonly OptionsFactory<TOptions> original = new(setups, postSetups, validations);

        public TOptions Create(string name)
        {
            try { return original.Create(name); }
            catch (OptionsValidationException refusal)
            {
                refused.Refusal = refusal;
                throw;
            }
        }
    }
}
