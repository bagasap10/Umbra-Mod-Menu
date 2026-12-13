# Umbra Suite 4.2.0 · Hallowed Concepts

Version 4.2.0 improves the Windows x64 menu for Risk of Rain 2 Steam build **27247517**. The menu and launcher target .NET Framework 4.8.

- Searchable catalogs locate the first visible entry by row ID and stop at the bottom of the viewport. Dividers, gaps, partially visible rows, keyboard scrolling, and clicks during scrolling retain their positions and behavior.
- The closed menu schedules the watermark on repaint after window cleanup. The overview, watermark and footer reuse formatted strings, and visible panels refresh their labels when the underlying values change. Pending key capture avoids building dictionaries and regular expressions each tick.
- Opacity updates reuse the window background texture, styles, and skin. Equal rounded colors share a texture. The icon cache permits up to 128 loads, evicts completed handles, and reacquires stale handles.
- Optional diagnostics report whole-frame duration, menu IMGUI duration, heap size, garbage collections, and main-thread allocations when the runtime supports that counter. [Enable performance diagnostics](USAGE.md#performance-diagnostics)

## Warmed mock measurements

Five warmed trials on Windows x64 compared the pre-release working tree, which already culled off-screen catalog rows with a linear scan, with 4.2.0. The table shows median time and approximate managed bytes per operation. The stand-ins exercised the production menu code, with mock game drawing, settings persistence, and menu rebuilds. Timing excludes Unity rendering and gameplay.

| Scenario | Time before → 4.2.0 | Managed bytes before → 4.2.0 |
| --- | ---: | ---: |
| Closed frame, layout and repaint | 0.81 → 0.30 µs | 217 → 0 |
| Overview frame, layout and repaint | 34.00 → 16.26 µs | 12,684 → 0 |
| Scrolling frame, 1,000 catalog rows | 52.58 → 15.10 µs | 9,015 → 0 |
| Update while waiting for a binding | 5.31 → 0.17 µs | 10,904 → 0 |
| Update completing a rebind | 6.51 → 0.49 µs | 10,597 → 49 |
| Repaint after changing opacity | 491.50 → 25.11 µs | 151,504 → 778 |

In the opacity sequence, mock texture creation fell from 34 per repaint to zero after warm-up. Real Unity frame timing and input still need an in-game pass.

## Files

Extract **Umbra-Suite-4.2.0-win-x64.zip** as a complete bundle. The buildable source is in **Umbra-Suite-4.2.0-source.zip**. Verify both archives with **SHA256SUMS.txt**.

[Usage and troubleshooting](USAGE.md) · [4.1.4 release notes](release-notes-4.1.4.md)
