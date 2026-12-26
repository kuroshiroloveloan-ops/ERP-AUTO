using System;
using System.Collections.Generic;
using System.Reflection;

namespace DigiFlowErp.Tests
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class FactAttribute : Attribute { }

    public static class Assert
    {
        public static void True(bool condition, string message)
        {
            if (!condition) throw new Exception("Assert.True failed: " + message);
        }

        public static void False(bool condition, string message)
        {
            if (condition) throw new Exception("Assert.False failed: " + message);
        }

        public static void Equal<T>(T expected, T actual, string label)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new Exception(string.Format("Assert.Equal failed ({0}): expected [{1}], actual [{2}]", label, expected, actual));
            }
        }

        public static void Contains(string expectedSubstring, string actual, string label)
        {
            if (actual == null || actual.IndexOf(expectedSubstring, StringComparison.OrdinalIgnoreCase) < 0)
            {
                throw new Exception(string.Format("Assert.Contains failed ({0}): [{1}] not found in [{2}]", label, expectedSubstring, actual));
            }
        }

        public static void Throws<TException>(Action action, string label) where TException : Exception
        {
            bool thrown = false;
            try
            {
                action();
            }
            catch (TException)
            {
                thrown = true;
            }
            if (!thrown)
            {
                throw new Exception(string.Format("Assert.Throws<{0}> failed ({1}): no matching exception thrown.", typeof(TException).Name, label));
            }
        }
    }

    public static class TestRunner
    {
        [STAThread]
        public static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            int passed = 0;
            int failed = 0;
            var failures = new List<string>();

            foreach (Type t in Assembly.GetExecutingAssembly().GetTypes())
            {
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance))
                {
                    if (m.GetCustomAttributes(typeof(FactAttribute), false).Length == 0) continue;
                    string testName = t.Name + "." + m.Name;
                    try
                    {
                        object instance = m.IsStatic ? null : Activator.CreateInstance(t);
                        m.Invoke(instance, null);
                        passed++;
                        Console.WriteLine("  [PASS] " + testName);
                    }
                    catch (TargetInvocationException tie)
                    {
                        failed++;
                        Exception inner = tie.InnerException != null ? tie.InnerException : tie;
                        string msg = testName + " -> " + inner.Message;
                        failures.Add(msg);
                        Console.WriteLine("  [FAIL] " + msg);
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        string msg = testName + " -> " + ex.Message;
                        failures.Add(msg);
                        Console.WriteLine("  [FAIL] " + msg);
                    }
                }
            }

            Console.WriteLine(string.Format("SUMMARY: {0} passed, {1} failed", passed, failed));
            return failed == 0 ? 0 : 1;
        }
    }
}
