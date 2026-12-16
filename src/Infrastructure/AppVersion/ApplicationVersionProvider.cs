using System.CodeDom.Compiler;
using System.Reflection;

namespace IC.Interview.BlockchainTracker.Infrastructure.AppVersion;

internal sealed class ApplicationVersionProvider : IApplicationVersionProvider
{
    public string? Sha { get; }
    public string? Commit { get; }
    public DateTime? CommitDate { get; }

    public ApplicationVersionProvider()
    {
        var thisAssemblyType = Assembly.GetEntryAssembly()?.GetType("ThisAssembly");
        if (thisAssemblyType is null)
            return;

        if (!thisAssemblyType.IsDefined(typeof(GeneratedCodeAttribute)) ||
            thisAssemblyType.GetCustomAttribute<GeneratedCodeAttribute>()!.Tool != "Nerdbank.GitVersioning.Tasks")
            return;

        foreach (var fieldInfo in thisAssemblyType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy))
        {
            switch (fieldInfo.Name)
            {
                case "GitCommitId":
                    var sha = ReadStringField(fieldInfo);
                    if (!string.IsNullOrEmpty(sha))
                    {
                        Sha = sha;
                        Commit = sha[..10];
                    }
                    continue;
                case "GitCommitDate":
                    if (fieldInfo.FieldType != typeof(DateTime))
                        continue;

                    CommitDate = (DateTime?)fieldInfo.GetValue(null)!;
                    continue;
            }
        }
    }

    private static string? ReadStringField(FieldInfo fieldInfo)
    {
        if (fieldInfo.FieldType != typeof(string))
            return null;

        return (string?)fieldInfo.GetValue(null);
    }
}
