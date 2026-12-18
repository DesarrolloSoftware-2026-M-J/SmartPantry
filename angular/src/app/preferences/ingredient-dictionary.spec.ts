import {
  INGREDIENT_SUGGESTIONS,
  normalizeIngredient,
  toSpanishIngredient,
} from './ingredient-dictionary';

describe('ingredient-dictionary', () => {
  describe('normalizeIngredient', () => {
    it('quita prefijo de idioma, acentos y signos, y pasa a minúsculas', () => {
      expect(normalizeIngredient('en:Skimmed-Milk-Powder')).toBe('skimmed milk powder');
      expect(normalizeIngredient('Harína')).toBe('harina');
      expect(normalizeIngredient('  maní ')).toBe('mani');
    });

    it('devuelve vacío si no hay texto', () => {
      expect(normalizeIngredient('   ')).toBe('');
    });
  });

  describe('toSpanishIngredient', () => {
    it.each([
      ['en:milk', 'leche'],
      ['en:peanuts', 'maní'],
      ['en:added-sugar', 'azúcar añadido'],
      ['en:wheat-flour', 'harina de trigo'],
      ['EN:Sugar', 'azúcar'],
    ])('traduce %s a %s', (tag, expected) => {
      expect(toSpanishIngredient(tag)).toBe(expected);
    });

    it('devuelve undefined si no está en el diccionario o está vacío', () => {
      expect(toSpanishIngredient('en:ginger')).toBeUndefined();
      expect(toSpanishIngredient('')).toBeUndefined();
    });
  });

  describe('INGREDIENT_SUGGESTIONS', () => {
    it('tiene al menos 100 términos, sin repetidos', () => {
      expect(INGREDIENT_SUGGESTIONS.length).toBeGreaterThanOrEqual(100);
      expect(new Set(INGREDIENT_SUGGESTIONS).size).toBe(INGREDIENT_SUGGESTIONS.length);
    });

    it('incluye términos en español y en inglés', () => {
      expect(INGREDIENT_SUGGESTIONS).toContain('leche');
      expect(INGREDIENT_SUGGESTIONS).toContain('milk');
    });

    it('todas las sugerencias se pueden traducir al español', () => {
      const sinNombre = INGREDIENT_SUGGESTIONS.filter(term => toSpanishIngredient(term) === undefined);
      expect(sinNombre).toEqual([]);
    });
  });
});
