using System;
using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Netcode;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.GameData.Crops;
using StardewValley.Network;
using StardewValley.TerrainFeatures;

namespace ProductiveSpouses;

internal sealed class ModEntry : Mod
{
	public override void Entry(IModHelper helper)
	{
		helper.Events.GameLoop.DayStarted += OnDayStarted;

		var harmony = new Harmony(ModManifest.UniqueID);

		ObjectPatches.Initialize(Monitor, harmony);
	}

	private void OnDayStarted(object? sender, DayStartedEventArgs e)
	{
		try
		{
			PetAllAnimals();
			HarvestAllCrops();
			Monitor.Log("Finished all chores for the day", LogLevel.Info);
		}
		catch (Exception ex)
		{
			Monitor.Log($"Failed one or more operations: {ex}", LogLevel.Error);
		}
	}

	private void PetAllAnimals()
	{
		var farm = Game1.getFarm();

		var farmAnimals = farm.getAllFarmAnimals();

		foreach (var farmAnimal in farmAnimals)
		{
			farmAnimal.pet(Game1.player);
		}

		Monitor.Log($"Pet {farmAnimals.Count()} Farm animals", LogLevel.Debug);
	}

	private void HarvestAllCrops()
	{
		ObjectPatches.PLAY_SOUNDS_AT_LOCATION = false;
		ObjectPatches.INTERCEPT_INVENTORY_ITEMS = true;

		try
		{
			var farm = Game1.getFarm();

			HarvestCrops(farm.terrainFeatures);

			var greenHouses = farm.buildings.Where(x => x is GreenhouseBuilding) as GreenhouseBuilding[];
			if (greenHouses is not null)
			{
				foreach (var greenHouse in greenHouses)
				{
					if (greenHouse is null || greenHouse.isUnderConstruction())
					{
						continue;
					}

					HarvestCrops(greenHouse.GetIndoors().terrainFeatures);
				}
			}

			AddCropDialogueToSpouse();
		}
		finally
		{
			ObjectPatches.PLAY_SOUNDS_AT_LOCATION = true;
			ObjectPatches.INTERCEPT_INVENTORY_ITEMS = false;
			ObjectPatches.ITEMS_TO_ADD_TO_INVENTORY.Clear();
		}

	}

	private void HarvestCrops(NetVector2Dictionary<TerrainFeature, NetRef<TerrainFeature>> terrainFeatures)
	{
		var cropTiles = terrainFeatures.Pairs.Where(spot => spot.Value is HoeDirt hoeDirt && hoeDirt.readyForHarvest()).ToArray();

		foreach (var crop in cropTiles)
		{
			var cropLocation = crop.Key;
			var cropTile = crop.Value as HoeDirt;
			if (cropTile is null)
			{
				Monitor.Log($"Failed to get crop at {cropLocation}", LogLevel.Warn);
				continue;
			}

			var harvested = cropTile.crop.harvest((int)cropLocation.X, (int)cropLocation.Y, cropTile);

			switch (cropTile.crop.GetHarvestMethod())
			{
				case HarvestMethod.Grab:
					if (harvested)
					{
						cropTile.destroyCrop(showAnimation: false);
					}
					break;
				case HarvestMethod.Scythe:
					cropTile.destroyCrop(showAnimation: false);
					break;
				default:
					break;
			}
		}
	}

	private void AddCropDialogueToSpouse()
	{
		var spouse = Game1.player.getSpouse();
		var harvestToAddStringBuilder = new System.Text.StringBuilder();
		foreach (var item in ObjectPatches.ITEMS_TO_ADD_TO_INVENTORY)
		{
			harvestToAddStringBuilder.Append('[');
			harvestToAddStringBuilder.Append(item.QualifiedItemId);
			harvestToAddStringBuilder.Append(']');
		}

		spouse.addExtraDialogue(new Dialogue(spouse, "", $"I harvested the crops for you! {harvestToAddStringBuilder}$h"));
		Monitor.Log($"Harvested {ObjectPatches.ITEMS_TO_ADD_TO_INVENTORY.Count()} crops", LogLevel.Debug);
	}
}