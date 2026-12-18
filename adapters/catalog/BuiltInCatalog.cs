// SPDX-License-Identifier: GPL-2.0-only
using EasyMyp.Universal;
namespace EasyMyp.Adapters;
// Application composition is outside Universal Core and CLI.
// Add a reviewed adapter project and register it here; no arbitrary DLL discovery.
public static class BuiltInCatalog {
 public static ArchiveEngine Create(){var engine=new ArchiveEngine();engine.Register(new MypAdapter());engine.Register(new ZipAdapter());return engine;}
}
