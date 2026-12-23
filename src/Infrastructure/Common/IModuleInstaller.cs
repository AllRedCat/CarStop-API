using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CarStop.Infrastructure.Common;

public interface IModuleInstaller
{
    void Install(IServiceCollection services, IConfiguration configuration);
}

public static class ModuleInstallerExtensions
{
    public static IServiceCollection InstallModulesFromAssemblies(
        this IServiceCollection services,
        IConfiguration configuration,
        params Assembly[] assemblies)
    {
        var targetAssemblies = assemblies is { Length: > 0 }
            ? assemblies.Append(typeof(IModuleInstaller).Assembly).Distinct().ToArray()
            : [typeof(IModuleInstaller).Assembly];

        var installerTypes = targetAssemblies
            .SelectMany(GetLoadableTypes)
            .Where(t =>
                typeof(IModuleInstaller).IsAssignableFrom(t) &&
                t is { IsClass: true, IsAbstract: false } &&
                t.GetConstructor(Type.EmptyTypes) is not null)
            .OrderBy(t => t.FullName, StringComparer.Ordinal)
            .ToList();

        foreach (var installerType in installerTypes)
        {
            var installer = (IModuleInstaller)Activator.CreateInstance(installerType)!;
            installer.Install(services, configuration);
        }

        return services;
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null)!;
        }
    }
}
