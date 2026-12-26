using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Corvo.Nfse.Tests.Contract;

/// <summary>
/// Calls every public method of every resource with a workspace client and compares each request with the
/// vendored contract: <c>Corvo-Workspace</c> goes exactly where the operation lists it.
/// </summary>
public class WorkspaceHeaderContractTests
{
    private const string WorkspaceId = "11111111-1111-4111-8111-111111111111";

    [Fact]
    public async Task Every_method_sends_the_header_only_where_the_contract_lists_it()
    {
        var operations = LoadOperations();
        var handler = TestHandler.Sequence("""{"data":null}""");
        using var client = new CorvoClient(new CorvoOptions
        {
            ApiKey = TestClient.ApiKey,
            BaseUrl = TestClient.BaseUrl,
            WorkspaceId = WorkspaceId,
            HttpMessageHandler = handler,
        });
        var reached = new HashSet<string>();
        var outside = new HashSet<string>();
        var wrong = new List<string>();

        foreach (var (name, target, method) in Methods(client, typeof(CorvoClient), ""))
        {
            var before = handler.Requests.Count;
            await Invoke(target, method);
            Assert.True(handler.Requests.Count > before, $"{name} sent no request");

            foreach (var request in handler.Requests.Skip(before))
            {
                var path = new Uri(request.Url).AbsolutePath["/v1".Length..];
                var operation = operations
                    .Where(o => o.Verb == request.Method.Method && o.Path.IsMatch(path))
                    .OrderBy(o => o.Parameters) // a literal route wins over one with {parameters}
                    .FirstOrDefault();
                var sent = request.Headers.ContainsKey("Corvo-Workspace");
                if (operation is null)
                {
                    outside.Add($"{request.Method} {path}");
                }
                else
                {
                    reached.Add(operation.Id);
                }

                if (sent != (operation?.TakesWorkspace ?? false))
                {
                    wrong.Add($"{name} {request.Method} {path}: header sent = {sent}");
                }
            }
        }

        Assert.Empty(wrong);
        Assert.Empty(operations.Select(o => o.Id).Except(reached));
        Assert.Equal(128, reached.Count);
        // /plans/quote is not in the contract either, but it matches the /plans/{slug} template above.
        Assert.Equal(["GET /health/ready"], outside);
    }

    private sealed record Operation(string Id, string Verb, Regex Path, int Parameters, bool TakesWorkspace);

    private static List<Operation> LoadOperations()
    {
        var file = System.IO.Path.Combine(AppContext.BaseDirectory, "spec", "openapi.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        return (from path in doc.RootElement.GetProperty("paths").EnumerateObject()
                from operation in path.Value.EnumerateObject()
                where operation.Name != "parameters"
                select new Operation(
                    operation.Value.GetProperty("operationId").GetString()!,
                    operation.Name.ToUpperInvariant(),
                    new Regex("^" + Regex.Replace(path.Name, @"\{[^}]+\}", "[^/]+") + "$"),
                    path.Name.Count(c => c == '{'),
                    operation.Value.TryGetProperty("parameters", out var parameters) &&
                    parameters.EnumerateArray().Any(p =>
                        p.TryGetProperty("$ref", out var reference) &&
                        reference.GetString() == "#/components/parameters/CorvoWorkspace")))
            .ToList();
    }

    private static IEnumerable<(string Name, object Target, MethodInfo Method)> Methods(object target, Type type, string prefix)
    {
        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!property.PropertyType.Name.EndsWith("Resource", StringComparison.Ordinal))
            {
                continue;
            }

            var resource = property.GetValue(target)!;
            var name = prefix + property.Name;
            foreach (var method in property.PropertyType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (!method.IsSpecialName)
                {
                    yield return ($"{name}.{method.Name}", resource, method);
                }
            }

            foreach (var nested in Methods(resource, property.PropertyType, name + "."))
            {
                yield return nested;
            }
        }
    }

    private static async Task Invoke(object target, MethodInfo method)
    {
        var arguments = method.GetParameters()
            .Select(p => p.ParameterType == typeof(CancellationToken) ? CancellationToken.None : Dummy(p.ParameterType, 0))
            .ToArray();
        var returned = method.Invoke(target, arguments)!;
        if (returned is Task task)
        {
            await task;
            return;
        }

        var item = method.ReturnType.GetGenericArguments()[0];
        await (Task)typeof(WorkspaceHeaderContractTests)
            .GetMethod(nameof(Drain), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(item)
            .Invoke(null, [returned])!;
    }

    private static async Task Drain<T>(IAsyncEnumerable<T> items)
    {
        await foreach (var _ in items)
        {
        }
    }

    /// <summary>A value good enough to build a request with.</summary>
    private static object? Dummy(Type type, int depth)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(string))
        {
            return "1";
        }

        if (type == typeof(byte[]))
        {
            return new byte[] { 1 };
        }

        if (type.IsValueType)
        {
            return Activator.CreateInstance(type);
        }

        if (type.IsArray)
        {
            return Array.CreateInstance(type.GetElementType()!, 0);
        }

        if (type.IsInterface)
        {
            var arguments = type.GetGenericArguments();
            return arguments.Length == 1
                ? Array.CreateInstance(arguments[0], 0)
                : Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(arguments));
        }

        if (type.IsAbstract || depth > 3)
        {
            return null;
        }

        var constructor = type.GetConstructors()
            .OrderBy(c => c.GetParameters().Length)
            .FirstOrDefault();
        if (constructor is null)
        {
            return RuntimeHelpers.GetUninitializedObject(type);
        }

        var value = constructor.Invoke(constructor.GetParameters().Select(p => Dummy(p.ParameterType, depth + 1)).ToArray());

        // "required" members have no default: give the reference ones a value.
        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.CanWrite && property.GetIndexParameters().Length == 0 && !property.PropertyType.IsValueType && property.GetValue(value) is null)
            {
                property.SetValue(value, Dummy(property.PropertyType, depth + 1));
            }
        }

        return value;
    }
}
