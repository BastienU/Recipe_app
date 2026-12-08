namespace RecipeApp.Web.Services;

/// <summary>
/// French labels of the utensils sent by the API as enum names.
/// </summary>
public static class UtensilLabels
{
	public static readonly IReadOnlyList<(string Key, string Label)> All =
	[
		("Hob", "Plaques de cuisson"),
		("Oven", "Four"),
		("Microwave", "Micro-ondes"),
		("FoodProcessorCooker", "Robot cuiseur (type Thermomix)"),
		("Multicooker", "Multicuiseur (type Cookeo)"),
		("PressureCooker", "Autocuiseur (cocotte-minute)"),
		("DutchOven", "Cocotte en fonte"),
		("HandBlender", "Mixeur plongeant"),
		("Blender", "Blender"),
		("StandMixer", "Robot pâtissier"),
		("HandMixer", "Batteur électrique"),
		("AirFryer", "Friteuse sans huile"),
		("DeepFryer", "Friteuse"),
		("Steamer", "Cuiseur vapeur"),
		("WaffleIron", "Gaufrier"),
		("CrepeMaker", "Crêpière"),
		("RacletteMachine", "Appareil à raclette"),
		("Grill", "Barbecue ou plancha")
	];

	/// <summary>
	/// Returns the French label of a utensil, or the raw key if unknown.
	/// </summary>
	public static string Label(string key)
	{
		return All.FirstOrDefault(u => u.Key == key).Label ?? key;
	}
}
