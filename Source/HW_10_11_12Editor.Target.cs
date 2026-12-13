// © Skillbox, 2024

using UnrealBuildTool;
using System.Collections.Generic;

public class HW_10_11_12EditorTarget : TargetRules
{
	public HW_10_11_12EditorTarget(TargetInfo Target) : base(Target)
	{
		Type = TargetType.Editor;
		DefaultBuildSettings = BuildSettingsVersion.V5;

		ExtraModuleNames.AddRange( new string[] { "HomeWork" } );
	}
}
