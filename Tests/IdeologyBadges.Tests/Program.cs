using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace IdeologyBadges.Tests
{
    internal static class Program
    {
        private static int Main()
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolveTestDependency;

            try
            {
                Type suite = Assembly.GetExecutingAssembly().GetType(
                    "IdeologyBadges.Tests.TestSuite",
                    true);
                MethodInfo run = suite.GetMethod("Run", BindingFlags.NonPublic | BindingFlags.Static);
                return (int)run.Invoke(null, null);
            }
            catch (TargetInvocationException exception)
            {
                Console.Error.WriteLine(exception.InnerException ?? exception);
                return 1;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                return 1;
            }
        }

        private static Assembly ResolveTestDependency(object sender, ResolveEventArgs args)
        {
            string assemblyName = new AssemblyName(args.Name).Name;
            string directory = assemblyName == "0Harmony"
                ? Environment.GetEnvironmentVariable("HARMONY_DIR")
                : Environment.GetEnvironmentVariable("RIMWORLD_MANAGED_DIR");

            if (string.IsNullOrEmpty(directory))
            {
                return null;
            }

            string assemblyPath = Path.Combine(directory, assemblyName + ".dll");
            return File.Exists(assemblyPath) ? Assembly.LoadFrom(assemblyPath) : null;
        }
    }

    internal static class TestSuite
    {
        private const float Tolerance = 0.0001f;

        private static readonly IReadOnlyList<TestCase> TestCases = new[]
        {
            new TestCase("layout uses the upper-right corner at 100% scale", LayoutAtOneHundredPercent),
            new TestCase("layout scales badge, padding, and backing together", LayoutScalesProportionally),
            new TestCase("layout rejects malformed or undersized entries", LayoutRejectsInvalidInputs),
#if NET10_0_OR_GREATER
            new TestCase("1.7 loads the matching assembly folder", VersionContract),
#endif
            new TestCase("Harmony patch targets the verified RimWorld draw method", HarmonyTargetContract),
            new TestCase("postfix and bootstrap annotations remain intact", PatchAndBootstrapContract),
            new TestCase("RimWorld ideology icon API contract remains available", IdeologyApiContract)
        };

        internal static int Run()
        {
            int failures = 0;

            foreach (TestCase testCase in TestCases)
            {
                try
                {
                    testCase.Body();
                    Console.WriteLine("PASS: " + testCase.Name);
                }
                catch (Exception exception)
                {
                    failures++;
                    Console.Error.WriteLine("FAIL: " + testCase.Name);
                    Console.Error.WriteLine(exception);
                }
            }

            Console.WriteLine();
            Console.WriteLine(
                failures == 0
                    ? "All " + TestCases.Count + " tests passed."
                    : failures + " of " + TestCases.Count + " tests failed.");

            return failures == 0 ? 0 : 1;
        }

        private static void LayoutAtOneHundredPercent()
        {
            Rect badgeRect;
            Rect backingRect;
            bool result = BadgeLayout.TryCalculate(
                new Rect(100f, 20f, 48f, 48f),
                1f,
                out badgeRect,
                out backingRect);

            AssertTrue(result, "A normal vanilla entry should produce badge rectangles.");
            AssertRect(new Rect(132f, 22f, 14f, 14f), badgeRect, "badge");
            AssertRect(new Rect(131f, 21f, 16f, 16f), backingRect, "backing");
        }

        private static void LayoutScalesProportionally()
        {
            Rect badgeRect;
            Rect backingRect;
            bool result = BadgeLayout.TryCalculate(
                new Rect(10f, 30f, 72f, 72f),
                1.5f,
                out badgeRect,
                out backingRect);

            AssertTrue(result, "A scaled vanilla entry should produce badge rectangles.");
            AssertRect(new Rect(58f, 33f, 21f, 21f), badgeRect, "scaled badge");
            AssertRect(new Rect(56.5f, 31.5f, 24f, 24f), backingRect, "scaled backing");
        }

        private static void LayoutRejectsInvalidInputs()
        {
            Rect ignoredBadge;
            Rect ignoredBacking;

            AssertFalse(
                BadgeLayout.TryCalculate(new Rect(0f, 0f, 48f, 48f), 0f, out ignoredBadge, out ignoredBacking),
                "A zero scale must be rejected.");
            AssertFalse(
                BadgeLayout.TryCalculate(new Rect(0f, 0f, 48f, 48f), float.NaN, out ignoredBadge, out ignoredBacking),
                "A non-finite scale must be rejected.");
            AssertFalse(
                BadgeLayout.TryCalculate(new Rect(0f, 0f, 17f, 48f), 1f, out ignoredBadge, out ignoredBacking),
                "An entry narrower than the badge and padding must be rejected.");
            AssertFalse(
                BadgeLayout.TryCalculate(new Rect(float.PositiveInfinity, 0f, 48f, 48f), 1f, out ignoredBadge, out ignoredBacking),
                "A non-finite entry coordinate must be rejected.");
        }

#if NET10_0_OR_GREATER
        private static void VersionContract()
        {
            AssertEqual("1.7", typeof(Pawn).Assembly.GetName().Version.ToString(2), "game version");
            var about = System.Xml.Linq.XDocument.Load("../About/About.xml");
            var folders = System.Xml.Linq.XDocument.Load("../LoadFolders.xml");
            foreach (string version in new[] { "1.6", "1.7" })
            {
                AssertTrue(System.Linq.Enumerable.Any(about.Root.Element("supportedVersions").Elements("li"),
                    item => item.Value == version), "Missing supported version " + version);
                var folder = System.Linq.Enumerable.Single(folders.Root.Element("v" + version).Elements("li")).Value;
                AssertEqual(version == "1.6" ? "/" : "1.7", folder, "load folder");
                string dll = Path.Combine("..", folder.Trim('/'), "Assemblies", "IdeologyBadges.dll");
                AssertTrue(File.Exists(dll), "Missing " + dll);
            }
        }
#endif

        private static void HarmonyTargetContract()
        {
            HarmonyMethod patch = HarmonyMethodExtensions.GetMergedFromType(typeof(ColonistBarIdeologyBadgePatch));

            AssertEqual(typeof(ColonistBarColonistDrawer), patch.declaringType, "patched type");
            AssertEqual(nameof(ColonistBarColonistDrawer.DrawColonist), patch.methodName, "patched method name");
            AssertTypeSequence(
                new[] { typeof(Rect), typeof(Pawn), typeof(Map), typeof(bool), typeof(bool) },
                patch.argumentTypes,
                "patched argument types");

            MethodInfo target = patch.declaringType.GetMethod(patch.methodName, patch.argumentTypes);
            AssertNotNull(target, "The exact target method must exist in the referenced RimWorld assembly.");
            AssertEqual(typeof(void), target.ReturnType, "target return type");
            AssertEqual("rect", target.GetParameters()[0].Name, "Harmony rectangle binding");
            AssertEqual("colonist", target.GetParameters()[1].Name, "Harmony pawn binding");
#if NET10_0_OR_GREATER
            System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(IdeologyBadgesBootstrap).TypeHandle);
            var patches = Harmony.GetPatchInfo(target);
            AssertTrue(System.Linq.Enumerable.Any(patches.Postfixes,
                patchInfo => patchInfo.owner == "patrickmee.ideologybadges"), "Badge postfix was not installed.");
#endif
        }

        private static void PatchAndBootstrapContract()
        {
            MethodInfo postfix = typeof(ColonistBarIdeologyBadgePatch).GetMethod(
                "DrawIdeologyBadge",
                BindingFlags.NonPublic | BindingFlags.Static);

            AssertNotNull(postfix, "The badge postfix method must exist.");
            AssertTrue(
                postfix.IsDefined(typeof(HarmonyPostfix), false),
                "The badge drawing method must remain a Harmony postfix.");
            AssertTypeSequence(
                new[] { typeof(Rect), typeof(Pawn) },
                Array.ConvertAll(postfix.GetParameters(), parameter => parameter.ParameterType),
                "postfix argument types");

            Type bootstrap = typeof(IdeologyBadgesBootstrap);
            AssertTrue(
                bootstrap.IsDefined(typeof(StaticConstructorOnStartup), false),
                "The bootstrap must remain a RimWorld startup type.");
            AssertNotNull(bootstrap.TypeInitializer, "The bootstrap must have a static constructor.");

            FieldInfo harmonyId = bootstrap.GetField("HarmonyId", BindingFlags.NonPublic | BindingFlags.Static);
            AssertNotNull(harmonyId, "The bootstrap Harmony ID constant must exist.");
            AssertEqual("patrickmee.ideologybadges", harmonyId.GetRawConstantValue(), "Harmony ID");
        }

        private static void IdeologyApiContract()
        {
            PropertyInfo pawnIdeology = typeof(Pawn).GetProperty(nameof(Pawn.Ideo));
            PropertyInfo icon = typeof(Ideo).GetProperty(nameof(Ideo.Icon));
            PropertyInfo color = typeof(Ideo).GetProperty(nameof(Ideo.Color));
            MethodInfo drawIcon = typeof(Ideo).GetMethod(nameof(Ideo.DrawIcon), new[] { typeof(Rect) });

            AssertNotNull(pawnIdeology, "Pawn.Ideo must exist.");
            AssertEqual(typeof(Ideo), pawnIdeology.PropertyType, "Pawn.Ideo type");
            AssertNotNull(icon, "Ideo.Icon must exist.");
            AssertEqual(typeof(Texture2D), icon.PropertyType, "Ideo.Icon type");
            AssertNotNull(color, "Ideo.Color must exist.");
            AssertEqual(typeof(Color), color.PropertyType, "Ideo.Color type");
            AssertNotNull(drawIcon, "Ideo.DrawIcon(Rect) must exist.");
            AssertEqual(typeof(void), drawIcon.ReturnType, "Ideo.DrawIcon return type");
        }

        private static void AssertRect(Rect expected, Rect actual, string description)
        {
            AssertNear(expected.x, actual.x, description + " x");
            AssertNear(expected.y, actual.y, description + " y");
            AssertNear(expected.width, actual.width, description + " width");
            AssertNear(expected.height, actual.height, description + " height");
        }

        private static void AssertNear(float expected, float actual, string description)
        {
            if (Math.Abs(expected - actual) > Tolerance)
            {
                throw new InvalidOperationException(
                    description + ": expected " + expected + ", got " + actual + ".");
            }
        }

        private static void AssertTypeSequence(Type[] expected, Type[] actual, string description)
        {
            AssertNotNull(actual, description + " must not be null.");
            AssertEqual(expected.Length, actual.Length, description + " count");

            for (int index = 0; index < expected.Length; index++)
            {
                AssertEqual(expected[index], actual[index], description + " at index " + index);
            }
        }

        private static void AssertTrue(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void AssertFalse(bool condition, string message)
        {
            AssertTrue(!condition, message);
        }

        private static void AssertNotNull(object value, string message)
        {
            AssertTrue(value != null, message);
        }

        private static void AssertEqual(object expected, object actual, string description)
        {
            if (!Equals(expected, actual))
            {
                throw new InvalidOperationException(
                    description + ": expected " + expected + ", got " + actual + ".");
            }
        }

        private sealed class TestCase
        {
            internal TestCase(string name, Action body)
            {
                Name = name;
                Body = body;
            }

            internal string Name { get; private set; }

            internal Action Body { get; private set; }
        }
    }
}
