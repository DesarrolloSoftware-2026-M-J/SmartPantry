# Genera angular/src/app/preferences/ingredient-dictionary.data.ts
# a partir de IngredientDictionary.cs (la fuente de verdad es el backend).
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root "src\SmartPantry.Domain.Shared\PreferenceAlerts\IngredientDictionary.cs"
$target = Join-Path $root "angular\src\app\preferences\ingredient-dictionary.data.ts"

$cs = Get-Content $source -Encoding UTF8 -Raw
$found = [regex]::Matches($cs, 'new\("([^"]*)",\s*"([^"]*)"\)')
if ($found.Count -eq 0) { throw "No se encontraron entradas en $source" }

function Quote([string]$list) {
  ($list -split '\|' | ForEach-Object { "'" + $_.Trim() + "'" }) -join ', '
}

$rows = foreach ($m in $found) {
  "  { es: [$(Quote $m.Groups[1].Value)], en: [$(Quote $m.Groups[2].Value)] },"
}

$header = @(
  "// GENERADO por scripts/generate-ingredient-dictionary.ps1 a partir de IngredientDictionary.cs.",
  "// No editar a mano: si cambia el diccionario de C#, volver a correr el script.",
  "",
  "export interface IngredientEntry {",
  "  es: string[];",
  "  en: string[];",
  "}",
  "",
  "export const INGREDIENT_ENTRIES: IngredientEntry[] = ["
)

$content = ($header + $rows + @("];")) -join "`n"
[System.IO.File]::WriteAllText($target, $content + "`n", (New-Object System.Text.UTF8Encoding $false))
Write-Host "Entradas generadas: $($found.Count)"