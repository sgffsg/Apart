using System.Collections.Generic;
using System.IO;
using Scripts.Core;
using Scripts.Data;
using Scripts.Data.Actor;
using Scripts.Data.Conflict;
using Scripts.Data.Level;
using Scripts.Data.Location;
using Scripts.View;
using UnityEditor;
using UnityEngine;

namespace Scripts.Editor
{
    public sealed class ApartLevelEditorWindow : EditorWindow
    {
        private static readonly string[] SectionTitles =
        {
            "Уровень",
            "Локации",
            "Акторы",
            "Конфликты"
        };

        private LevelsDB database;
        private LevelData level;
        private int currentLevel = 1;
        private int section;
        private Vector2 scroll;
        private bool dirty;
        private string databasePath;
        private string status = string.Empty;
        private MessageType statusType = MessageType.Info;
        private ActorGraphics actorGraphics;

        [MenuItem("Apart/Levels/Level Editor")]
        public static void Open()
        {
            ApartLevelEditorWindow window = GetWindow<ApartLevelEditorWindow>(false, "Level Editor", true);
            window.minSize = new Vector2(620f, 640f);
            window.Show();
        }

        private void OnEnable()
        {
            databasePath = "Assets/Resources/" + LinkKeeper.levelsDatabase + ".asset";
            LoadDatabase();
            actorGraphics = FindActorGraphics();
        }

        private void OnFocus()
        {
            if (database == null)
                LoadDatabase();

            actorGraphics = FindActorGraphics();
        }

        private void OnLostFocus()
        {
            Flush();
        }

        private void OnGUI()
        {
            if (dirty)
                Flush();

            DrawDatabaseField();

            if (database == null)
            {
                DrawMissingDatabase();
                return;
            }

            if (level == null)
            {
                DrawEmptyDatabase();
                return;
            }

            EnsureConflictSize();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawHeader();
            DrawLevelNavigation();

            if (level == null)
            {
                EditorGUILayout.EndScrollView();
                return;
            }

            section = GUILayout.Toolbar(section, SectionTitles);
            DrawStatus();
            DrawValidationStrip();

            switch (section)
            {
                case 0:
                    DrawBasics();
                    break;
                case 1:
                    DrawLocations();
                    break;
                case 2:
                    DrawActors();
                    break;
                case 3:
                    DrawConflicts();
                    break;
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawDatabaseField()
        {
            LevelsDB picked = (LevelsDB)EditorGUILayout.ObjectField("База уровней", database, typeof(LevelsDB), false);
            if (picked == database)
                return;

            Flush();
            database = picked;
            currentLevel = 1;
            level = null;
            if (database != null)
                LoadLevel();
        }

        private void DrawMissingDatabase()
        {
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "База уровней не найдена. Ожидался ассет:\n" + databasePath,
                MessageType.Warning);

            if (GUILayout.Button("Создать базу уровней", GUILayout.Height(28f)))
                CreateDatabase();
        }

        private void DrawEmptyDatabase()
        {
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("В базе пока нет уровней.", MessageType.Info);
            if (GUILayout.Button("Добавить уровень", GUILayout.Height(28f)))
                AddLevel();
        }

        private void DrawHeader()
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Перезагрузить", GUILayout.Width(110f)))
            {
                if (!dirty || EditorUtility.DisplayDialog("Apart", "Отменить несохранённые изменения?", "Да", "Нет"))
                {
                    LoadLevel();
                    status = "Данные перезагружены.";
                    statusType = MessageType.Info;
                }
            }

            if (GUILayout.Button("Показать ассет", GUILayout.Width(110f)))
                EditorGUIUtility.PingObject(database);

            if (GUILayout.Button("Сохранить", GUILayout.Width(90f)))
            {
                dirty = true;
                Flush();
                status = "Сохранено.";
                statusType = MessageType.Info;
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label(databasePath, EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawStatus()
        {
            if (string.IsNullOrEmpty(status))
                return;

            EditorGUILayout.HelpBox(status, statusType);
        }

        private void DrawLevelNavigation()
        {
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Level", GUILayout.Width(150f));

            if (GUILayout.Button(new GUIContent("<<", "Перейти к предыдущему уровню"), GUILayout.Width(50f)))
                SwitchLevel(currentLevel - 1);

            string changeLevel = GUILayout.TextField(currentLevel.ToString(), GUILayout.Width(50f));
            int parsed;
            if (int.TryParse(changeLevel, out parsed) && parsed != currentLevel)
                SwitchLevel(parsed);

            if (GUILayout.Button(new GUIContent(">>", "Перейти к следующему уровню"), GUILayout.Width(50f)))
                SwitchLevel(currentLevel + 1);

            if (GUILayout.Button(new GUIContent("+", "Добавить новый уровень"), GUILayout.Width(25f)))
                AddLevel();

            if (GUILayout.Button(new GUIContent("D", "Дублировать текущий уровень"), GUILayout.Width(25f)))
                DuplicateLevel();

            if (GUILayout.Button(new GUIContent("-", "Удалить текущий уровень"), GUILayout.Width(25f)))
                RemoveLevel();

            EditorGUILayout.EndHorizontal();

            if (level == null)
                return;

            int actorCount = level.Actors == null ? 0 : level.Actors.Count;
            GUILayout.Space(5f);
            GUILayout.Label(
                (level.LevelName ?? "Без названия") + "  •  " + actorCount + " актор(ов)",
                EditorStyles.boldLabel);
        }

        private void DrawValidationStrip()
        {
            List<string> errors = level.ValidateDefinition();
            if (errors.Count == 0)
                return;

            EditorGUILayout.HelpBox("Проверка определения:\n" + string.Join("\n", errors.ToArray()), MessageType.Warning);
        }

        private void DrawBasics()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Основное", EditorStyles.boldLabel);

            string levelName = EditorGUILayout.TextField("Название", level.LevelName);
            if (levelName != level.LevelName)
            {
                level.LevelName = levelName;
                dirty = true;
            }

            EditorGUILayout.LabelField("Номер уровня", currentLevel.ToString());

            int capacity = Mathf.Max(1, EditorGUILayout.IntField("Вместимость лодки", level.BoatCapacity));
            if (capacity != level.BoatCapacity)
            {
                level.BoatCapacity = capacity;
                dirty = true;
            }

            float duration = Mathf.Max(0.05f, EditorGUILayout.FloatField("Длительность переправы", level.BoatMoveDuration));
            if (!Mathf.Approximately(duration, level.BoatMoveDuration))
            {
                level.BoatMoveDuration = duration;
                dirty = true;
            }

            bool allowEmpty = EditorGUILayout.Toggle("Разрешать пустую лодку", level.AllowEmptyBoat);
            if (allowEmpty != level.AllowEmptyBoat)
            {
                level.AllowEmptyBoat = allowEmpty;
                dirty = true;
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Пороги звёзд", EditorStyles.boldLabel);

            int three = Mathf.Max(1, EditorGUILayout.IntField("3★ — не больше переправ", level.ThreeStarCrossings));
            if (three != level.ThreeStarCrossings)
            {
                level.ThreeStarCrossings = three;
                dirty = true;
            }

            int two = Mathf.Max(level.ThreeStarCrossings, EditorGUILayout.IntField("2★ — не больше переправ", level.TwoStarCrossings));
            if (two != level.TwoStarCrossings)
            {
                level.TwoStarCrossings = two;
                dirty = true;
            }
        }

        private void DrawLocations()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Локации (порядок = линия маршрута)", EditorStyles.boldLabel);

            if (level.Locations == null)
                level.Locations = new List<LocationData>();

            int removeIndex = -1;
            for (int i = 0; i < level.Locations.Count; i++)
            {
                LocationData location = level.Locations[i];
                if (location == null)
                    continue;

                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label((i + 1).ToString(), GUILayout.Width(24f));
                GUILayout.Label(
                    i == level.BoatStartLocationIndex ? "старт" : i == level.FinishLocationIndex ? "финиш" : "по пути",
                    GUILayout.Width(60f));
                if (GUILayout.Button("↑", GUILayout.Width(26f)))
                    MoveLocation(i, -1);
                if (GUILayout.Button("↓", GUILayout.Width(26f)))
                    MoveLocation(i, 1);
                if (GUILayout.Button("×", GUILayout.Width(26f)))
                    removeIndex = i;
                EditorGUILayout.EndHorizontal();

                string id = EditorGUILayout.TextField("Id", location.Id);
                if (!string.IsNullOrEmpty(id) && id != location.Id)
                {
                    RenameLocationReferences(location.Id, id);
                    location.Id = id;
                    dirty = true;
                }

                string displayName = EditorGUILayout.TextField("Название", location.DisplayName);
                if (displayName != location.DisplayName)
                {
                    location.DisplayName = displayName;
                    dirty = true;
                }

                LocationType type = (LocationType)EditorGUILayout.EnumPopup("Тип", location.Type);
                if (type != location.Type)
                {
                    if (type == LocationType.StartBank || type == LocationType.FinishBank)
                    {
                        for (int k = 0; k < level.Locations.Count; k++)
                        {
                            LocationData other = level.Locations[k];
                            if (other == null || k == i)
                                continue;
                            if (other.Type == type)
                                other.Type = LocationType.Island;
                        }
                    }

                    location.Type = type;
                    dirty = true;
                }

                EditorGUILayout.EndVertical();
            }

            if (removeIndex >= 0)
                RemoveLocation(removeIndex);

            EditorGUILayout.Space();
            if (GUILayout.Button("Добавить локацию"))
                AddLocation();
        }

        private void DrawActors()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Акторы", EditorStyles.boldLabel);

            if (level.Actors == null)
                level.Actors = new List<ActorData>();

            GetLocationOptions(out string[] locationIds, out string[] locationLabels);

            int removeIndex = -1;
            for (int i = 0; i < level.Actors.Count; i++)
            {
                ActorData actor = level.Actors[i];
                if (actor == null)
                    continue;

                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label((i + 1).ToString(), GUILayout.Width(24f));
                if (GUILayout.Button("↑", GUILayout.Width(26f)))
                    MoveActor(i, -1);
                if (GUILayout.Button("↓", GUILayout.Width(26f)))
                    MoveActor(i, 1);
                if (GUILayout.Button("×", GUILayout.Width(26f)))
                    removeIndex = i;
                EditorGUILayout.EndHorizontal();

                DrawActorId(actor);

                string displayName = EditorGUILayout.TextField("Название", actor.DisplayName);
                if (displayName != actor.DisplayName)
                {
                    actor.DisplayName = displayName;
                    dirty = true;
                }

                if (locationIds.Length == 0)
                {
                    EditorGUILayout.HelpBox("Нет локаций: сначала добавьте локации.", MessageType.Warning);
                }
                else
                {
                    int startIndex = IndexOf(locationIds, actor.StartLocationId);
                    int newStartIndex = EditorGUILayout.Popup("Старт", Mathf.Max(0, startIndex), locationLabels);
                    if (newStartIndex != startIndex)
                    {
                        actor.StartLocationId = locationIds[newStartIndex];
                        dirty = true;
                    }

                    int targetIndex = IndexOf(locationIds, actor.TargetLocationId);
                    int newTargetIndex = EditorGUILayout.Popup("Финиш", Mathf.Max(0, targetIndex), locationLabels);
                    if (newTargetIndex != targetIndex)
                    {
                        actor.TargetLocationId = locationIds[newTargetIndex];
                        dirty = true;
                    }
                }

                EditorGUILayout.EndVertical();
            }

            if (removeIndex >= 0)
                RemoveActor(removeIndex);

            EditorGUILayout.Space();
            if (GUILayout.Button("Добавить актора"))
                AddActor();
        }

        private void DrawActorId(ActorData actor)
        {
            List<string> ids = GetActorIds();
            if (ids.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "ActorGraphics не найден или пуст — выберите актора после настройки каталога.",
                    MessageType.Warning);
                return;
            }

            string[] options = new string[ids.Count + 1];
            options[0] = "(не выбран)";
            for (int i = 0; i < ids.Count; i++)
                options[i + 1] = ids[i];

            int current = ids.IndexOf(actor.Id);
            int picked = EditorGUILayout.Popup("Id", Mathf.Max(0, current + 1), options);

            if (picked == 0)
            {
                if (!string.IsNullOrEmpty(actor.Id))
                {
                    actor.Id = string.Empty;
                    dirty = true;
                }

                EditorGUILayout.HelpBox("Выберите Id из ActorGraphics.", MessageType.Warning);
                return;
            }

            string chosen = ids[picked - 1];
            if (chosen != actor.Id)
            {
                actor.Id = chosen;
                dirty = true;
            }

            ActorElement element = actorGraphics != null ? actorGraphics.Get(actor.Id) : null;
            if (element == null || element.Prefab == null)
                EditorGUILayout.HelpBox("Для этого Id не найден Prefab в ActorGraphics.", MessageType.Warning);
        }

        private void DrawConflicts()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Конфликты", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Отметьте пары, которые нельзя оставлять без присмотра. Матрица симметрична: " +
                "отметка автоматически ставится в обе стороны.",
                MessageType.Info);

            if (level.Actors == null || level.Actors.Count < 2)
            {
                EditorGUILayout.HelpBox("Нужно минимум два актора.", MessageType.Warning);
                return;
            }

            if (level.Conflicts == null)
                level.Conflicts = new ConflictMatrix();
            level.Conflicts.EnsureSize(level.Actors.Count);

            int size = level.Actors.Count;
            List<string> names = new List<string>(size);
            for (int i = 0; i < size; i++)
                names.Add(ActorLabel(level.Actors[i], i));

            float width = Mathf.Max(220f, EditorGUIUtility.currentViewWidth - 24f);
            Rect gridRect = GUILayoutUtility.GetRect(width, ConflictGridGUI.GetHeight(size));
            ConflictGridGUI.Draw(
                gridRect,
                names,
                size,
                (row, column) => level.Conflicts.IsIncompatible(row, column),
                (row, column, value) =>
                {
                    level.Conflicts.SetIncompatible(row, column, value);
                    dirty = true;
                });

            EditorGUILayout.Space();
            if (GUILayout.Button("Очистить все конфликты"))
            {
                level.Conflicts.Clear();
                dirty = true;
            }

            List<string> pairs = BuildConflictPairs();
            if (pairs.Count > 0)
                EditorGUILayout.HelpBox(string.Join("\n", pairs.ToArray()), MessageType.None);
        }

        private void LoadDatabase()
        {
            database = AssetDatabase.LoadAssetAtPath<LevelsDB>(databasePath);
            currentLevel = 1;
            level = null;
            dirty = false;

            if (database != null)
                LoadLevel();
        }

        private void LoadLevel()
        {
            if (database == null || database.GetLastLevelNumber() == 0)
            {
                level = null;
                dirty = false;
                return;
            }

            currentLevel = Mathf.Clamp(currentLevel, 1, database.GetLastLevelNumber());
            level = database.GetLevel(currentLevel);
            dirty = false;
        }

        private void SwitchLevel(int number)
        {
            if (database == null)
                return;

            number = Mathf.Clamp(number, 1, Mathf.Max(1, database.GetLastLevelNumber()));
            if (number == currentLevel && level != null)
                return;

            Flush();
            currentLevel = number;
            LoadLevel();
        }

        private void AddLevel()
        {
            if (database == null)
                return;

            Flush();
            database.AddLevel();
            currentLevel = database.GetLastLevelNumber();
            LoadLevel();
            status = "Уровень добавлен.";
            statusType = MessageType.Info;
        }

        private void DuplicateLevel()
        {
            if (database == null || level == null)
                return;

            Flush();
            database.AddLevelFromTemplate(level);
            currentLevel = database.GetLastLevelNumber();
            LoadLevel();
            status = "Уровень скопирован.";
            statusType = MessageType.Info;
        }

        private void RemoveLevel()
        {
            if (database == null || level == null)
                return;

            if (database.GetLastLevelNumber() <= 1)
            {
                status = "Нельзя удалить последний уровень.";
                statusType = MessageType.Warning;
                return;
            }

            Flush();
            database.RemoveLevel(currentLevel);
            currentLevel = Mathf.Clamp(currentLevel, 1, Mathf.Max(1, database.GetLastLevelNumber()));
            LoadLevel();
            status = "Уровень удалён.";
            statusType = MessageType.Info;
        }

        private void CreateDatabase()
        {
            string directory = Path.GetDirectoryName(databasePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
                AssetDatabase.Refresh();
            }

            LevelsDB created = ScriptableObject.CreateInstance<LevelsDB>();
            created.levels = new List<LevelData>();
            AssetDatabase.CreateAsset(created, databasePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            database = created;
            currentLevel = 1;
            level = null;
            status = "База создана: " + databasePath;
            statusType = MessageType.Info;
        }

        private void Flush()
        {
            if (!dirty || database == null || level == null)
            {
                dirty = false;
                return;
            }

            database.EditLevel(currentLevel, level);
            dirty = false;
        }

        private void EnsureConflictSize()
        {
            if (level == null)
                return;

            if (level.Conflicts == null)
            {
                level.Conflicts = new ConflictMatrix();
                dirty = true;
            }

            int before = level.Conflicts.Size;
            level.Conflicts.EnsureSize(level.Actors == null ? 0 : level.Actors.Count);
            if (level.Conflicts.Size != before)
                dirty = true;
        }

        private void AddLocation()
        {
            if (level.Locations == null)
                level.Locations = new List<LocationData>();

            LocationData location = new LocationData
            {
                Id = UniqueLocationId("island"),
                DisplayName = "Новая локация",
                Type = LocationType.Island
            };

            level.Locations.Add(location);
            dirty = true;
        }

        private void RemoveLocation(int index)
        {
            if (level.Locations == null || index < 0 || index >= level.Locations.Count)
                return;

            LocationData removed = level.Locations[index];
            string removedId = removed == null ? string.Empty : removed.Id;
            level.Locations.RemoveAt(index);

            if (level.Actors != null)
            {
                string fallbackStart = DefaultStartId();
                string fallbackTarget = DefaultTargetId();
                for (int i = 0; i < level.Actors.Count; i++)
                {
                    ActorData actor = level.Actors[i];
                    if (actor == null)
                        continue;

                    if (!string.IsNullOrEmpty(removedId) && actor.StartLocationId == removedId)
                        actor.StartLocationId = fallbackStart;
                    if (!string.IsNullOrEmpty(removedId) && actor.TargetLocationId == removedId)
                        actor.TargetLocationId = fallbackTarget;
                }
            }

            level.EnsureIntegrity();
            dirty = true;
        }

        private void MoveLocation(int index, int delta)
        {
            if (level.Locations == null)
                return;

            int target = index + delta;
            if (index < 0 || index >= level.Locations.Count || target < 0 || target >= level.Locations.Count)
                return;

            LocationData moved = level.Locations[index];
            level.Locations[index] = level.Locations[target];
            level.Locations[target] = moved;
            dirty = true;
        }

        private void RenameLocationReferences(string oldId, string newId)
        {
            if (level.Actors == null || string.IsNullOrEmpty(oldId) || string.IsNullOrEmpty(newId))
                return;

            for (int i = 0; i < level.Actors.Count; i++)
            {
                ActorData actor = level.Actors[i];
                if (actor == null)
                    continue;

                if (actor.StartLocationId == oldId)
                    actor.StartLocationId = newId;
                if (actor.TargetLocationId == oldId)
                    actor.TargetLocationId = newId;
            }
        }

        private void AddActor()
        {
            if (level.Actors == null)
                level.Actors = new List<ActorData>();

            ActorData actor = new ActorData
            {
                Id = string.Empty,
                DisplayName = "Новый актор",
                StartLocationId = DefaultStartId(),
                TargetLocationId = DefaultTargetId()
            };

            level.Actors.Add(actor);
            EnsureConflictSize();
            dirty = true;
        }

        private void RemoveActor(int index)
        {
            if (level.Actors == null || index < 0 || index >= level.Actors.Count)
                return;

            List<string> oldIds = CaptureActorIds();
            ConflictMatrix oldConflicts = level.Conflicts;
            level.Actors.RemoveAt(index);
            RebuildConflicts(oldIds, oldConflicts);
            dirty = true;
        }

        private void MoveActor(int index, int delta)
        {
            if (level.Actors == null)
                return;

            int target = index + delta;
            if (index < 0 || index >= level.Actors.Count || target < 0 || target >= level.Actors.Count)
                return;

            List<string> oldIds = CaptureActorIds();
            ConflictMatrix oldConflicts = level.Conflicts;
            ActorData moved = level.Actors[index];
            level.Actors[index] = level.Actors[target];
            level.Actors[target] = moved;
            RebuildConflicts(oldIds, oldConflicts);
            dirty = true;
        }

        private List<string> CaptureActorIds()
        {
            List<string> ids = new List<string>();
            if (level.Actors == null)
                return ids;

            for (int i = 0; i < level.Actors.Count; i++)
                ids.Add(level.Actors[i] == null ? string.Empty : level.Actors[i].Id);

            return ids;
        }

        private void RebuildConflicts(List<string> oldIds, ConflictMatrix oldConflicts)
        {
            int count = level.Actors == null ? 0 : level.Actors.Count;
            ConflictMatrix rebuilt = new ConflictMatrix();
            rebuilt.EnsureSize(count);

            if (oldConflicts != null && oldIds != null)
            {
                for (int i = 0; i < oldIds.Count; i++)
                {
                    int newI = FirstActorIndex(oldIds[i]);
                    if (newI < 0)
                        continue;

                    for (int j = i + 1; j < oldIds.Count; j++)
                    {
                        if (!oldConflicts.IsIncompatible(i, j))
                            continue;

                        int newJ = FirstActorIndex(oldIds[j]);
                        if (newJ < 0 || newJ == newI)
                            continue;

                        rebuilt.SetIncompatible(newI, newJ, true);
                    }
                }
            }

            level.Conflicts = rebuilt;
        }

        private int FirstActorIndex(string id)
        {
            if (level.Actors == null || string.IsNullOrEmpty(id))
                return -1;

            for (int i = 0; i < level.Actors.Count; i++)
            {
                if (level.Actors[i] != null && level.Actors[i].Id == id)
                    return i;
            }

            return -1;
        }

        private string UniqueLocationId(string preferred)
        {
            string candidate = preferred;
            int suffix = 2;
            while (level.Locations != null && level.Locations.Exists(location => location != null && location.Id == candidate))
            {
                candidate = preferred + "_" + suffix;
                suffix++;
            }

            return candidate;
        }

        private string DefaultStartId()
        {
            int index = level.BoatStartLocationIndex;
            if (level.Locations != null && index >= 0 && index < level.Locations.Count)
                return level.Locations[index].Id;

            return string.Empty;
        }

        private string DefaultTargetId()
        {
            int index = level.FinishLocationIndex;
            if (level.Locations != null && index >= 0 && index < level.Locations.Count)
                return level.Locations[index].Id;

            if (level.Locations != null && level.Locations.Count > 0)
                return level.Locations[level.Locations.Count - 1].Id;

            return string.Empty;
        }

        private void GetLocationOptions(out string[] ids, out string[] labels)
        {
            List<string> idList = new List<string>();
            List<string> labelList = new List<string>();

            if (level.Locations != null)
            {
                for (int i = 0; i < level.Locations.Count; i++)
                {
                    LocationData location = level.Locations[i];
                    if (location == null)
                        continue;

                    idList.Add(location.Id);
                    labelList.Add(string.IsNullOrEmpty(location.DisplayName)
                        ? location.Id
                        : location.DisplayName + " (" + location.Id + ")");
                }
            }

            ids = idList.ToArray();
            labels = labelList.ToArray();
        }

        private List<string> GetActorIds()
        {
            List<string> ids = new List<string>();

            if (actorGraphics == null)
                actorGraphics = FindActorGraphics();

            if (actorGraphics == null || actorGraphics.elements == null)
                return ids;

            for (int i = 0; i < actorGraphics.elements.Count; i++)
            {
                ActorElement element = actorGraphics.elements[i];
                if (element != null && !string.IsNullOrEmpty(element.Id) && !ids.Contains(element.Id))
                    ids.Add(element.Id);
            }

            return ids;
        }

        private static ActorGraphics FindActorGraphics()
        {
            string[] guids = AssetDatabase.FindAssets("t:ActorGraphics");
            if (guids == null || guids.Length == 0)
                return null;

            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            return AssetDatabase.LoadAssetAtPath<ActorGraphics>(path);
        }

        private static int IndexOf(string[] values, string value)
        {
            if (values == null || string.IsNullOrEmpty(value))
                return -1;

            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] == value)
                    return i;
            }

            return -1;
        }

        private static string ActorLabel(ActorData actor, int index)
        {
            if (actor == null)
                return (index + 1).ToString();

            if (!string.IsNullOrEmpty(actor.DisplayName))
                return actor.DisplayName;

            if (!string.IsNullOrEmpty(actor.Id))
                return actor.Id;

            return (index + 1).ToString();
        }

        private List<string> BuildConflictPairs()
        {
            List<string> pairs = new List<string>();
            if (level.Actors == null || level.Conflicts == null)
                return pairs;

            for (int i = 0; i < level.Actors.Count; i++)
            {
                for (int j = i + 1; j < level.Actors.Count; j++)
                {
                    if (level.Conflicts.IsIncompatible(i, j))
                    {
                        pairs.Add("• " + ActorLabel(level.Actors[i], i) + "  ↔  " + ActorLabel(level.Actors[j], j));
                    }
                }
            }

            return pairs;
        }
    }
}
