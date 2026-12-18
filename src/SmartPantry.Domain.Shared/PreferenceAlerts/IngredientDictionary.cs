using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartPantry.PreferenceAlerts;

/// <summary>
/// Diccionario estático es↔en de ingredientes comunes (singular y plural).
/// Se aplica al comparar (no al guardar): cada preferencia se expande a sus equivalentes.
/// Lo que no está en el diccionario se compara como siempre.
/// </summary>
public static class IngredientDictionary
{
    // OJO: el orden de los campos estáticos importa. Entries tiene que ir antes que Index.
    private static readonly IngredientEntry[] Entries =
    {
        // Lácteos y huevo
        new("leche|leches", "milk|milks"),
        new("leche en polvo|leche descremada en polvo", "milk powder|skimmed milk powder"),
        new("leche descremada", "skimmed milk|skim milk"),
        new("crema de leche|crema", "cream|creams"),
        new("manteca|mantequilla", "butter|butters"),
        new("queso|quesos", "cheese|cheeses"),
        new("yogur|yogures", "yogurt|yoghurt|yogurts|yoghurts"),
        new("suero de leche|suero", "whey|whey powder"),
        new("lactosa", "lactose"),
        new("caseína", "casein"),
        new("huevo|huevos", "egg|eggs"),
        new("clara de huevo", "egg white|egg whites"),
        new("yema de huevo", "egg yolk|egg yolks"),
        new("miel", "honey"),

        // Cereales y gluten
        new("trigo", "wheat"),
        new("harina de trigo", "wheat flour|wheat flours"),
        new("harina|harinas", "flour|flours"),
        new("gluten", "gluten"),
        new("avena", "oat|oats"),
        new("cebada", "barley"),
        new("centeno", "rye"),
        new("maíz|choclo", "corn|maize"),
        new("almidón de maíz|maicena", "corn starch|cornstarch|maize starch"),
        new("almidón|almidones", "starch|starches"),
        new("almidón modificado", "modified starch"),
        new("arroz", "rice"),
        new("harina de arroz", "rice flour"),
        new("pan|panes", "bread"),
        new("pan rallado", "breadcrumbs|bread crumbs"),
        new("pasta|fideos", "pasta|noodles"),
        new("sémola", "semolina"),
        new("malta", "malt"),
        new("quinoa", "quinoa"),
        new("cereales|cereal", "cereal|cereals"),

        // Frutos secos y semillas
        new("maní|manís|cacahuate|cacahuates|cacahuete|cacahuetes", "peanut|peanuts|groundnut|groundnuts"),
        new("frutos secos|fruto seco", "nut|nuts|tree nut|tree nuts"),
        new("nuez|nueces", "walnut|walnuts"),
        new("almendra|almendras", "almond|almonds"),
        new("avellana|avellanas", "hazelnut|hazelnuts"),
        new("castaña de cajú|anacardo|anacardos", "cashew|cashews|cashew nut|cashew nuts"),
        new("pistacho|pistachos", "pistachio|pistachios"),
        new("nuez pecán|pecán", "pecan|pecans"),
        new("macadamia|nuez de macadamia", "macadamia|macadamia nut|macadamia nuts"),
        new("nuez de Brasil|castaña de Pará", "brazil nut|brazil nuts"),
        new("piñón|piñones", "pine nut|pine nuts"),
        new("coco", "coconut|coconuts"),
        new("leche de coco", "coconut milk"),
        new("sésamo|ajonjolí|semillas de sésamo", "sesame|sesame seed|sesame seeds"),
        new("semillas de girasol", "sunflower seed|sunflower seeds"),
        new("lino|semillas de lino", "flax|flaxseed|linseed"),

        // Legumbres y soja
        new("soja|soya", "soy|soya|soybean|soybeans"),
        new("lecitina de soja", "soy lecithin|soya lecithin|soybean lecithin"),
        new("lecitina", "lecithin"),
        new("aceite de soja", "soybean oil|soya oil|soy oil"),
        new("lenteja|lentejas", "lentil|lentils"),
        new("garbanzo|garbanzos", "chickpea|chickpeas"),
        new("poroto|porotos|frijol|frijoles", "bean|beans"),
        new("arveja|arvejas|guisante|guisantes", "pea|peas"),
        new("altramuz|lupino", "lupin|lupine|lupins"),

        // Azúcares y edulcorantes
        new("azúcar|azúcares", "sugar|sugars"),
        new("azúcar añadido|azúcares añadidos", "added sugar|added sugars"),
        new("azúcar de caña", "cane sugar"),
        new("azúcar impalpable|azúcar glas", "icing sugar|powdered sugar"),
        new("jarabe de maíz", "corn syrup"),
        new("jarabe de glucosa", "glucose syrup"),
        new("jarabe de glucosa y fructosa|jarabe de maíz de alta fructosa", "glucose fructose syrup|high fructose corn syrup"),
        new("glucosa", "glucose"),
        new("fructosa", "fructose"),
        new("dextrosa", "dextrose"),
        new("maltodextrina", "maltodextrin"),
        new("sacarosa", "sucrose"),
        new("edulcorante|edulcorantes", "sweetener|sweeteners"),
        new("aspartamo", "aspartame"),
        new("sacarina", "saccharin"),
        new("sucralosa", "sucralose"),
        new("estevia|stevia", "stevia|steviol glycosides"),
        new("jarabe de arce", "maple syrup"),
        new("melaza", "molasses"),
        new("caramelo", "caramel"),

        // Grasas y aceites
        new("aceite|aceites", "oil|oils"),
        new("aceite de palma", "palm oil"),
        new("aceite de girasol", "sunflower oil"),
        new("aceite de oliva", "olive oil"),
        new("aceite de coco", "coconut oil"),
        new("aceite de colza|aceite de canola", "rapeseed oil|canola oil|colza oil"),
        new("aceite vegetal", "vegetable oil|vegetable oils"),
        new("aceite hidrogenado|grasa hidrogenada", "hydrogenated oil|hydrogenated fat|hydrogenated vegetable oil"),
        new("grasa|grasas", "fat|fats"),
        new("grasa vegetal", "vegetable fat|vegetable fats"),
        new("margarina", "margarine"),
        new("manteca de cacao", "cocoa butter"),

        // Otros ingredientes y aditivos
        new("cacao", "cocoa|cacao"),
        new("chocolate", "chocolate"),
        new("café", "coffee"),
        new("vainilla", "vanilla"),
        new("sal", "salt"),
        new("pimienta", "black pepper"),
        new("ajo", "garlic"),
        new("cebolla|cebollas", "onion|onions"),
        new("tomate|tomates", "tomato|tomatoes"),
        new("papa|papas|patata|patatas", "potato|potatoes"),
        new("zanahoria|zanahorias", "carrot|carrots"),
        new("apio", "celery"),
        new("mostaza", "mustard"),
        new("vinagre", "vinegar"),
        new("levadura", "yeast"),
        new("polvo de hornear|leudante", "baking powder|raising agent|raising agents"),
        new("bicarbonato de sodio", "sodium bicarbonate|baking soda"),
        new("gelatina", "gelatin|gelatine"),
        new("pectina", "pectin"),
        new("colorante|colorantes", "colour|colours|color|colors|colouring|coloring"),
        new("conservante|conservantes", "preservative|preservatives"),
        new("saborizante|saborizantes|aromatizante", "flavouring|flavoring|flavourings|flavorings"),
        new("emulsionante|emulsionantes", "emulsifier|emulsifiers"),
        new("antioxidante|antioxidantes", "antioxidant|antioxidants"),
        new("ácido cítrico", "citric acid"),
        new("ácido ascórbico", "ascorbic acid"),
        new("glutamato monosódico|glutamato", "monosodium glutamate|glutamate|msg"),
        new("sulfitos|sulfito|dióxido de azufre|anhídrido sulfuroso", "sulphite|sulphites|sulfite|sulfites|sulphur dioxide|sulfur dioxide"),
        new("vino", "wine"),
        new("alcohol", "alcohol"),
        new("especias|especia", "spice|spices"),

        // Carnes, pescados y mariscos
        new("carne|carnes", "meat|meats"),
        new("carne vacuna", "beef"),
        new("cerdo", "pork"),
        new("pollo", "chicken"),
        new("pescado|pescados", "fish"),
        new("atún", "tuna"),
        new("salmón", "salmon"),
        new("anchoa|anchoas", "anchovy|anchovies"),
        new("mariscos|marisco", "shellfish"),
        new("camarón|camarones|langostino|langostinos|gamba|gambas", "shrimp|shrimps|prawn|prawns"),
        new("crustáceos|crustáceo", "crustacean|crustaceans"),
        new("moluscos|molusco", "mollusc|molluscs|mollusk|mollusks"),
        new("calamar", "squid"),

        // Frutas
        new("manzana|manzanas", "apple|apples"),
        new("banana|bananas|banano", "banana|bananas"),
        new("naranja|naranjas", "orange|oranges"),
        new("limón|limones", "lemon|lemons"),
        new("frutilla|frutillas|fresa|fresas", "strawberry|strawberries"),
        new("uva|uvas", "grape|grapes"),
        new("durazno|duraznos|melocotón", "peach|peaches"),
        new("ananá|piña", "pineapple"),
        new("fruta|frutas", "fruit|fruits"),
    };

    private static readonly Dictionary<string, List<IngredientEntry>> Index = BuildIndex();

    /// <summary>Términos en español para sugerir al escribir (una por concepto).</summary>
    public static IReadOnlyList<string> SpanishTerms { get; } =
        Entries.Select(e => e.SpanishDisplay).Distinct().ToList();

    /// <summary>Términos en inglés para sugerir (una por concepto).</summary>
    public static IReadOnlyList<string> EnglishTerms { get; } =
        Entries.Select(e => e.EnglishDisplay).Distinct().ToList();

    /// <summary>
    /// Devuelve la preferencia normalizada más todas sus formas equivalentes (es/en, singular/plural).
    /// Si no está en el diccionario, solo devuelve la preferencia. Vacía si no hay texto.
    /// </summary>
    public static IReadOnlyList<string[]> Expand(string? preference)
    {
        var tokens = IngredientText.Tokenize(preference ?? string.Empty);
        if (tokens.Length == 0)
        {
            return Array.Empty<string[]>();
        }

        var key = string.Join(' ', tokens);
        var result = new List<string[]> { tokens };
        var seen = new HashSet<string> { key };

        if (Index.TryGetValue(key, out var entries))
        {
            foreach (var form in entries.SelectMany(e => e.Forms))
            {
                if (seen.Add(string.Join(' ', form)))
                {
                    result.Add(form);
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Nombre en español de una etiqueta (por ejemplo "en:added-sugar" -> "azúcar añadido").
    /// Null si no está en el diccionario.
    /// </summary>
    public static string? ToSpanish(string? tag)
    {
        var tokens = IngredientText.Tokenize(tag ?? string.Empty);
        if (tokens.Length == 0)
        {
            return null;
        }

        return Index.TryGetValue(string.Join(' ', tokens), out var entries)
            ? entries[0].SpanishDisplay
            : null;
    }

    private static Dictionary<string, List<IngredientEntry>> BuildIndex()
    {
        var index = new Dictionary<string, List<IngredientEntry>>();

        foreach (var entry in Entries)
        {
            foreach (var form in entry.Forms)
            {
                var key = string.Join(' ', form);
                if (!index.TryGetValue(key, out var list))
                {
                    list = new List<IngredientEntry>();
                    index[key] = list;
                }

                if (!list.Contains(entry))
                {
                    list.Add(entry);
                }
            }
        }

        return index;
    }

    private sealed class IngredientEntry
    {
        public IngredientEntry(string spanish, string english)
        {
            var es = spanish.Split('|');
            var en = english.Split('|');

            SpanishDisplay = es[0];
            EnglishDisplay = en[0];

            // Todas las formas normalizadas (sin acentos, minúsculas), sin repetir.
            Forms = es.Concat(en)
                .Select(IngredientText.Tokenize)
                .Where(tokens => tokens.Length > 0)
                .GroupBy(tokens => string.Join(' ', tokens))
                .Select(group => group.First())
                .ToArray();
        }

        public string SpanishDisplay { get; }

        public string EnglishDisplay { get; }

        public string[][] Forms { get; }
    }
}