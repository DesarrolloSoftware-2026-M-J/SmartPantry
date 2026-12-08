import { INGREDIENT_ENTRIES, IngredientEntry } from './ingredient-dictionary.data';

// Misma normalización que IngredientText.Tokenize del backend:
// minúsculas, sin acentos, sin prefijo de idioma ("en:"), todo lo no alfanumérico a espacio.
export function normalizeIngredient(value: string): string {
  return value
    .trim()
    .toLowerCase()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/^[a-z]{2,3}:/, '')
    .replace(/[^a-z0-9]+/g, ' ')
    .trim();
}

// Cada forma (es o en, singular o plural) apunta a su entrada; si se repite, gana la primera.
const INDEX = new Map<string, IngredientEntry>();
for (const entry of INGREDIENT_ENTRIES) {
  for (const form of [...entry.es, ...entry.en]) {
    const key = normalizeIngredient(form);
    if (key && !INDEX.has(key)) {
      INDEX.set(key, entry);
    }
  }
}

// "en:added-sugar" -> "azúcar añadido". Undefined si no está en el diccionario.
export function toSpanishIngredient(tag: string): string | undefined {
  const key = normalizeIngredient(tag);
  return key ? INDEX.get(key)?.es[0] : undefined;
}

// Sugerencias para el datalist: un término por concepto, en español y en inglés.
export const INGREDIENT_SUGGESTIONS: string[] = Array.from(
  new Set(INGREDIENT_ENTRIES.flatMap(entry => [entry.es[0], entry.en[0]].map(t => t.toLowerCase()))),
).sort((a, b) => a.localeCompare(b, 'es'));
