using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class NishantWebBuild
{
    [MenuItem("TL6/Build Phone Browser Game")]
    public static void Build()
    {
        string output = Environment.GetEnvironmentVariable("SHRIMP_WEB_OUTPUT");
        if (string.IsNullOrEmpty(output)) output = "Builds/Phone";
        PlayerSettings.productName = "Married to a Vampire Shrimp";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.initialMemorySize = 128;
        PlayerSettings.WebGL.maximumMemorySize = 1024;
        PlayerSettings.WebGL.template = "PROJECT:ShrimpPhone";
        PlayerSettings.WebGL.dataCaching = true;
        var options = new BuildPlayerOptions {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = output,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Web build failed: " + report.summary.result);
    }
}
