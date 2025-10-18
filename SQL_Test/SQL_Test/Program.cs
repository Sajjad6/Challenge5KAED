// Decompiled with JetBrains decompiler
// Type: SQL_Test.Program
// Assembly: SQL_Test, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: C5C37E6A-631B-4EF9-BBFB-B035730EBEA1
// Assembly location: D:\WeTransfer\wetransfer_setting_2025-10-09_1032\setting\Start\SQL_Test.exe

using System;
using System.Windows.Forms;

#nullable disable
namespace SQL_Test;

internal static class Program
{
  [STAThread]
  private static void Main()
  {
    Application.EnableVisualStyles();
    Application.SetCompatibleTextRenderingDefault(false);
    Application.Run((Form) new Form1());
  }
}
