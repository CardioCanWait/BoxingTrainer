using System.Text.Json;
using System.Xml.Linq;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Diagnostics;

/// <summary>
/// Guards the per-environment Firebase files in <c>firebase/</c> (BXT-35, same contract as CryptoFearGreedTracker CFGT-0020):
/// the dev and prod Remote Config templates (the contract and seed values that the pipeline's add-only sync pushes; live
/// values are owned by the Firebase console) must define the same parameters, so a parameter is never added to one
/// environment only and left on in-code defaults in the other. The four <c>AppUpdate__</c> parameters must stay strings
/// because the Builk make-version-required step reads them that way. <c>.firebaserc</c> must map each alias to the project
/// its <c>google-services.json</c> belongs to, and each google-services.json and iOS GoogleService-Info.plist must carry the
/// app identity their environment builds; a mix-up would send dev traffic to the prod project. No Firebase CLI config may be
/// checked in, because a hand-run deploy replaces the whole live template.
/// </summary>
[TestFixture]
public sealed class FirebaseEnvironmentFilesTests
{
    private static readonly string RepoRoot = Path.GetFullPath(Path.Combine(
        TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", ".."));

    private static readonly string[] RequiredStringParameters =
    [
        "AppUpdate__RequiredVersion",
        "AppUpdate__RequiredVersionCode",
        "AppUpdate__SamsungRequiredVersion",
        "AppUpdate__SamsungRequiredVersionCode",
    ];

    private static JsonElement Load(params string[] relativePath)
    {
        var path = Path.Combine([RepoRoot, .. relativePath]);
        Assert.That(File.Exists(path), Is.True, $"Missing {path}");
        return JsonDocument.Parse(File.ReadAllText(path)).RootElement;
    }

    private static string[] ParameterKeys(string environment)
        => Load("firebase", environment, "remoteconfig.template.json")
            .GetProperty("parameters").EnumerateObject().Select(p => p.Name).Order().ToArray();

    [Test]
    public void RemoteConfigTemplates_DefineTheSameParametersInDevAndProd()
    {
        Assert.That(ParameterKeys("dev"), Is.EqualTo(ParameterKeys("prod")));
    }

    [TestCase("dev")]
    [TestCase("prod")]
    public void RemoteConfigTemplate_ParametersAreWellFormed(string environment)
    {
        var parameters = Load("firebase", environment, "remoteconfig.template.json").GetProperty("parameters");

        foreach (var parameter in parameters.EnumerateObject())
        {
            var value = parameter.Value.GetProperty("defaultValue").GetProperty("value").GetString();
            Assert.That(value, Is.Not.Null.And.Not.Empty, $"{environment}:{parameter.Name} needs a default value");
            if (parameter.Value.GetProperty("valueType").GetString() == "NUMBER")
                Assert.That(double.TryParse(value, out _), Is.True, $"{environment}:{parameter.Name} must be numeric");
        }
    }

    [TestCase("dev")]
    [TestCase("prod")]
    public void RemoteConfigTemplate_DeclaresTheAppUpdateParametersAsStrings(string environment)
    {
        var parameters = Load("firebase", environment, "remoteconfig.template.json").GetProperty("parameters");

        foreach (var name in RequiredStringParameters)
        {
            Assert.That(parameters.TryGetProperty(name, out var parameter), Is.True, $"{environment} must declare {name}");
            Assert.That(parameter.GetProperty("valueType").GetString(), Is.EqualTo("STRING"),
                $"{environment}:{name} must be a string for the Builk make-version-required step");
        }
    }

    [TestCase("dev", "boxingtrainer-dev", "com.cardiocanwait.sports.boxingtrainer.dev")]
    [TestCase("prod", "boxingtrainer-prod", "com.cardiocanwait.sports.boxingtrainer")]
    public void FirebaseFiles_AgreeOnProjectAndPackage_ForTheEnvironment(string environment, string projectId, string package)
    {
        var aliases = Load(".firebaserc").GetProperty("projects");
        var googleServices = Load("firebase", environment, "android", "google-services.json");

        Assert.That(aliases.GetProperty(environment).GetString(), Is.EqualTo(projectId));
        Assert.That(googleServices.GetProperty("project_info").GetProperty("project_id").GetString(), Is.EqualTo(projectId));
        Assert.That(
            googleServices.GetProperty("client")[0].GetProperty("client_info").GetProperty("android_client_info").GetProperty("package_name").GetString(),
            Is.EqualTo(package));
    }

    [TestCase("dev", "boxingtrainer-dev", "com.cardiocanwait.sports.boxingtrainer.dev")]
    [TestCase("prod", "boxingtrainer-prod", "com.cardiocanwait.sports.boxingtrainer")]
    public void IosFirebaseFiles_AgreeOnProjectAndBundle_ForTheEnvironment(
        string environment, string projectId, string bundleId)
    {
        var path = Path.Combine(RepoRoot, "firebase", environment, "ios", "GoogleService-Info.plist");
        Assert.That(File.Exists(path), Is.True, $"Missing {path}");
        var elements = XDocument.Load(path).Root!.Element("dict")!.Elements().ToArray();
        var values = elements.Chunk(2).ToDictionary(pair => pair[0].Value, pair => pair[1].Value);

        Assert.That(values["PROJECT_ID"], Is.EqualTo(projectId));
        Assert.That(values["BUNDLE_ID"], Is.EqualTo(bundleId));
        Assert.That(values["GOOGLE_APP_ID"], Does.Contain(":ios:"));
    }

    [Test]
    public void NoFirebaseCliConfigIsCheckedIn_SoAManualDeployCannotOverwriteTunedValues()
    {
        var configs = Directory.EnumerateFiles(RepoRoot, "firebase*.json", SearchOption.TopDirectoryOnly).ToList();

        Assert.That(configs, Is.Empty,
            "Publishing replaces the whole live Remote Config template; only the pipeline's add-only sync may publish.");
    }
}
