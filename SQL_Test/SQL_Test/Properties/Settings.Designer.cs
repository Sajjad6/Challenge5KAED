// Decompiled with JetBrains decompiler
// Type: SQL_Test.Properties.Settings
// Assembly: SQL_Test, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: C5C37E6A-631B-4EF9-BBFB-B035730EBEA1
// Assembly location: D:\WeTransfer\wetransfer_setting_2025-10-09_1032\setting\Start\SQL_Test.exe

using System.CodeDom.Compiler;
using System.Configuration;
using System.Diagnostics;
using System.Runtime.CompilerServices;

#nullable disable
namespace SQL_Test.Properties;

[CompilerGenerated]
[GeneratedCode("Microsoft.VisualStudio.Editors.SettingsDesigner.SettingsSingleFileGenerator", "16.6.0.0")]
internal sealed class Settings : ApplicationSettingsBase
{
  private static Settings defaultInstance = (Settings) SettingsBase.Synchronized((SettingsBase) new Settings());

  public static Settings Default
  {
    get
    {
      Settings defaultInstance = Settings.defaultInstance;
      return defaultInstance;
    }
  }

  [UserScopedSetting]
  [DebuggerNonUserCode]
  [DefaultSettingValue("C:\\Users\\GFT-NOTE1\\Desktop\\UAENG_OLFR_V1.03\\ControlSW\\ControlSW\\bin\\Debug\\ControlSW.exe")]
  public string ZONE_A
  {
    get => (string) this[nameof (ZONE_A)];
    set => this[nameof (ZONE_A)] = (object) value;
  }

  [UserScopedSetting]
  [DebuggerNonUserCode]
  [DefaultSettingValue("C:\\Users\\GFT-NOTE1\\Desktop\\UAENG_OLFR_V1.03\\ControlSW_car\\ControlSW\\bin\\Debug\\ControlSW_car.exe")]
  public string ZONE_B
  {
    get => (string) this[nameof (ZONE_B)];
    set => this[nameof (ZONE_B)] = (object) value;
  }
}
