using System;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;

namespace UmbraMenu
{
    internal sealed class MenuPerformance
    {
        private static readonly Lazy<Func<long>> runtimeAllocationCounter =
            new Lazy<Func<long>>(() => ProbeAllocationCounter(typeof(GC)));
        private static readonly double millisecondsPerTick = 1000d / Stopwatch.Frequency;

        private readonly Action<string> log;
        private Func<long> allocationCounter;
        private long lastReport, lastAllocated;
        private int gc0, gc1, gc2;
        private int frames, guiPasses, pendingPasses;
        private double totalFrameMs, maxFrameMs;
        private long totalGuiTicks, maxGuiTicks, pendingGuiTicks;

        internal static MenuPerformance CreateIfEnabled(Action<string> log)
        {
            if (Environment.GetEnvironmentVariable("UMBRA_PERF_DIAGNOSTICS") != "1") return null;
            return new MenuPerformance(log, runtimeAllocationCounter.Value, Stopwatch.GetTimestamp());
        }

        internal MenuPerformance(Action<string> log, Func<long> allocationCounter, long now)
        {
            this.log = log;
            this.allocationCounter = allocationCounter;
            lastReport = now;
            lastAllocated = ReadAllocatedBytes() ?? 0;
            gc0 = GC.CollectionCount(0);
            gc1 = CollectionCount(1);
            gc2 = CollectionCount(2);
        }

        internal static Func<long> ProbeAllocationCounter(Type runtimeGc)
        {
            MethodInfo method = runtimeGc.GetMethod("GetAllocatedBytesForCurrentThread", BindingFlags.Public | BindingFlags.Static,
                null, Type.EmptyTypes, null);
            if (method == null || method.ReturnType != typeof(long)) return null;
            try { return (Func<long>)Delegate.CreateDelegate(typeof(Func<long>), method); }
            catch (ArgumentException) { return null; }
            catch (MethodAccessException) { return null; }
        }

        private long? ReadAllocatedBytes()
        {
            if (allocationCounter == null) return null;
            try
            {
                long value = allocationCounter();
                if (value >= 0) return value;
            }
            catch (NotSupportedException) { }
            catch (NotImplementedException) { }
            catch (MissingMethodException) { }
            catch (EntryPointNotFoundException) { }
            allocationCounter = null;
            return null;
        }

        internal void RecordGuiPass(long elapsedTicks)
        {
            pendingGuiTicks += elapsedTicks;
            pendingPasses++;
        }

        // The next Update closes the preceding frame after all its IMGUI passes.
        internal void RecordFrame(float unscaledDeltaSeconds, long now)
        {
            double frameMs = unscaledDeltaSeconds * 1000d;
            frames++;
            totalFrameMs += frameMs;
            maxFrameMs = Math.Max(maxFrameMs, frameMs);
            guiPasses += pendingPasses;
            totalGuiTicks += pendingGuiTicks;
            maxGuiTicks = Math.Max(maxGuiTicks, pendingGuiTicks);
            pendingPasses = 0;
            pendingGuiTicks = 0;
            if (now - lastReport < Stopwatch.Frequency) return;

            int nextGc0 = GC.CollectionCount(0), nextGc1 = CollectionCount(1), nextGc2 = CollectionCount(2);
            long? allocated = ReadAllocatedBytes();
            long heap = GC.GetTotalMemory(false);
            log(string.Format(CultureInfo.InvariantCulture,
                "Umbra performance | frames={0} frameAvgMs={1:F3} frameMaxMs={2:F3} | menuGuiPasses={3} menuGuiAvgMsPerFrame={4:F3} menuGuiMaxMsPerFrame={5:F3} | managedHeapBytes={6} gc0={7} gc1={8} gc2={9} mainThreadAllocatedBytes={10}",
                frames, totalFrameMs / frames, maxFrameMs, guiPasses, totalGuiTicks * millisecondsPerTick / frames,
                maxGuiTicks * millisecondsPerTick, heap, nextGc0 - gc0, GcDelta(nextGc1, gc1), GcDelta(nextGc2, gc2),
                allocated.HasValue ? Math.Max(0, allocated.Value - lastAllocated).ToString(CultureInfo.InvariantCulture) : "unavailable"));

            lastReport = now;
            lastAllocated = allocated ?? 0;
            gc0 = nextGc0;
            gc1 = nextGc1;
            gc2 = nextGc2;
            frames = guiPasses = 0;
            totalFrameMs = maxFrameMs = 0;
            totalGuiTicks = maxGuiTicks = 0;
        }

        private static int CollectionCount(int generation) => generation <= GC.MaxGeneration ? GC.CollectionCount(generation) : -1;

        private static string GcDelta(int current, int previous) =>
            current < 0 ? "unavailable" : (current - previous).ToString(CultureInfo.InvariantCulture);
    }
}
