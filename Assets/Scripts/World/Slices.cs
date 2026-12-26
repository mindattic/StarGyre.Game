using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace StarGyre
{
    /// <summary>
    /// Building a place a little at a time (RSG-T295). While one is being cut, "await Slices.Breath" in an async void builder stops there
    /// if the frame's share is spent, and goes on in a later frame. At any other time it does nothing and the builder runs straight
    /// through, as it always did. Everything stays on the main thread, and only one builder is ever on its way.
    /// </summary>
    internal static class Slices
    {
        static bool cutting;
        static long until;
        static Action rest;
        static Task owed;

        /// <summary>Another thread is at work on something of the place being built: the builder's next breath lasts until it is done.</summary>
        internal static void Owe(Task t) { if (cutting) owed = Owed ? Task.WhenAll(owed, t) : t; }
        static bool Owed => owed != null && !owed.IsCompleted;

        internal static bool Cutting => cutting;
        internal static bool Spent => Stopwatch.GetTimestamp() >= until;
        internal static Breather Breath => default;

        /// <summary>A new frame's share, in milliseconds.</summary>
        internal static void Share(float ms) => until = Stopwatch.GetTimestamp() + (long)(ms * 0.001f * Stopwatch.Frequency);

        /// <summary>Start a job, or with none go on with the one that stopped. True when it is finished.</summary>
        internal static bool Run(Scenic whose, Action job)
        {
            if (job == null && rest != null && Owed) { Share(0f); return false; }
            Action go = job ?? rest;
            rest = null;
            if (go == null) return true;
            cutting = true;
            MeshKit.Maker = whose;
            try { go(); }
            finally { cutting = false; MeshKit.Maker = null; }
            return rest == null;
        }

        /// <summary>What stopped half way is not wanted any more.</summary>
        internal static void Forget() => rest = null;

        internal readonly struct Breather : INotifyCompletion
        {
            public Breather GetAwaiter() => this;
            public bool IsCompleted => !cutting || rest != null || (!Spent && !Owed);
            public void GetResult() { }
            public void OnCompleted(Action on) => rest = on;
        }

        // ---------------------------------------------------------------- code made ready

        static readonly HashSet<Type> ready = new HashSet<Type>();

        /// <summary>Have a class's methods compiled before they are first called, one to each step: a long builder costs as much to compile as to run.</summary>
        internal static IEnumerator<bool> Compiled(Type t, Type upTo)
        {
            const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (; t != null && t != upTo && t != typeof(object); t = t.BaseType)
            {
                if (t.ContainsGenericParameters || !ready.Add(t)) continue;
                foreach (MethodInfo m in t.GetMethods(All))
                {
                    if (m.IsAbstract || m.ContainsGenericParameters) continue;
                    try { RuntimeHelpers.PrepareMethod(m.MethodHandle); }
                    catch (Exception) { }          // it is compiled when it is called, then
                    yield return true;
                }
                foreach (Type inner in t.GetNestedTypes(All))
                {
                    if (inner.ContainsGenericParameters || inner.IsEnum) continue;
                    IEnumerator<bool> more = Compiled(inner, inner.BaseType);
                    while (more.MoveNext()) yield return true;
                }
            }
        }
    }
}
