@echo off
echo Building AI Dialogue Mod...
dotnet build -c Release

echo.
echo Copying files to Mods folder...
xcopy "bin\Release\net6.0\AI_Dialogue_Mod.dll" "C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley\Mods\AIPersonalityMod\" /Y
xcopy "bin\Release\net6.0\Newtonsoft.Json.dll" "C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley\Mods\AIPersonalityMod\" /Y
xcopy "manifest.json" "C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley\Mods\AIPersonalityMod\" /Y
xcopy "i18n\default.json" "C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley\Mods\AIPersonalityMod\i18n\" /Y

echo.
echo Mod deployed successfully!
pause