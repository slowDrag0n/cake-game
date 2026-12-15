using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Toolbars;
using UnityEngine;

[InitializeOnLoad]
public static class StartSceneToolbar
{
	const string ElementPath = "Anees/Start Scene";
	const string PrefKey = "Anees.StartScene.PlayModeStartScenePath";
	const string CurrentSceneLabel = "Current Scene";

	static StartSceneToolbar()
	{
		ApplyPlayModeStartScene();
		EditorBuildSettings.sceneListChanged += OnBuildSceneListChanged;
	}

	[MainToolbarElement(ElementPath, defaultDockPosition = MainToolbarDockPosition.Middle)]
	public static MainToolbarElement CreateStartSceneDropdown()
	{
		var selectedLabel = GetSelectedDisplayName();
		var icon = EditorGUIUtility.IconContent("d_SceneAsset Icon").image as Texture2D;
		var content = new MainToolbarContent(
			$"Start Scene: {selectedLabel}",
			icon,
			"Scene to load when entering Play Mode");
		return new MainToolbarDropdown(content, ShowDropdownMenu);
	}

	static void ShowDropdownMenu(Rect dropDownRect)
	{
		var menu = new GenericMenu();
		var selectedPath = GetSelectedScenePath();

		menu.AddItem(new GUIContent(CurrentSceneLabel), string.IsNullOrEmpty(selectedPath), () =>
		{
			SetSelectedScenePath(string.Empty);
		});

		var buildScenes = EditorBuildSettings.scenes;
		if (buildScenes == null || buildScenes.Length == 0)
		{
			menu.AddSeparator(string.Empty);
			menu.AddDisabledItem(new GUIContent("No scenes in Build Settings"));
		}
		else
		{
			menu.AddSeparator(string.Empty);
			foreach (var scene in buildScenes)
			{
				if (string.IsNullOrEmpty(scene.path))
					continue;

				var scenePath = scene.path;
				var sceneName = Path.GetFileNameWithoutExtension(scenePath);
				var label = scene.enabled ? sceneName : $"{sceneName} (disabled)";
				menu.AddItem(new GUIContent(label), scenePath == selectedPath, () =>
				{
					SetSelectedScenePath(scenePath);
				});
			}
		}

		menu.DropDown(dropDownRect);
	}

	static void SetSelectedScenePath(string scenePath)
	{
		EditorPrefs.SetString(PrefKey, scenePath ?? string.Empty);
		ApplyPlayModeStartScene();
		MainToolbar.Refresh(ElementPath);
	}

	static string GetSelectedScenePath()
	{
		return EditorPrefs.GetString(PrefKey, string.Empty);
	}

	static string GetSelectedDisplayName()
	{
		var selectedPath = GetSelectedScenePath();
		if (string.IsNullOrEmpty(selectedPath))
			return CurrentSceneLabel;

		return Path.GetFileNameWithoutExtension(selectedPath);
	}

	static void ApplyPlayModeStartScene()
	{
		var selectedPath = GetSelectedScenePath();
		if (string.IsNullOrEmpty(selectedPath))
		{
			EditorSceneManager.playModeStartScene = null;
			return;
		}

		if (!IsInBuildSettings(selectedPath))
		{
			EditorPrefs.SetString(PrefKey, string.Empty);
			EditorSceneManager.playModeStartScene = null;
			return;
		}

		var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(selectedPath);
		if (sceneAsset == null)
		{
			EditorPrefs.SetString(PrefKey, string.Empty);
			EditorSceneManager.playModeStartScene = null;
			return;
		}

		EditorSceneManager.playModeStartScene = sceneAsset;
	}

	static bool IsInBuildSettings(string scenePath)
	{
		var buildScenes = EditorBuildSettings.scenes;
		if (buildScenes == null)
			return false;

		foreach (var scene in buildScenes)
		{
			if (scene.path == scenePath)
				return true;
		}

		return false;
	}

	static void OnBuildSceneListChanged()
	{
		ApplyPlayModeStartScene();
		MainToolbar.Refresh(ElementPath);
	}
}
