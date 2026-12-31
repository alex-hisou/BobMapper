using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using BobMapper.Model;
using BobMapper.Model.Injector;
using BobMapper.Model.MapObjects;
using BobMapper.Services;
using BobMapper.View;
using BobMapper.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using static BobMapper.Model.MapManager;

namespace BobMapper.ViewModel
{
    internal partial class EditorViewModel : ViewModelBase
    {
        public Selections CurrentSelections { get; set; }
        public ViewportData CurrentViewportData { get; set; }
        public GizmoData CurrentGizmoData { get; set; }
        public string FileName { get; set; }
        public LayerData CurrentLayerData { get; set; }
        public ObjectCollection CurrentObjectCollection { get; set; }
        public Map CurrentMap { get; set; }
        public MapProperties CurrentMapProperties { get; set; }
        public EditingInteractions CurrentEditingInteractions { get; set; }
        public PlaceObjectPreviewData PlaceObjectPreviewData { get; set; }

        public EditorViewModel(string filename)
        {
            FileName = filename;
            CurrentMap = JsonMapParse.LoadData(filename);
            CurrentMapProperties = CurrentMap.mapProperties;
            CurrentMapProperties.TilesetChanged += ChangeTileset;
            CurrentMapProperties.IsApartmentChanged += UpdateFloorOpacities;
            CurrentViewportData = new ViewportData
            {
                ViewOffsetX = CurrentMapProperties.Width / -2,
                ViewOffsetY = CurrentMapProperties.Height / -2,
                CameraX = 0,
                CameraY = 0,
                ZoomX = 1,
                ZoomY = -1
            };
            CurrentSelections = new Selections();
            CurrentGizmoData = new GizmoData(CurrentSelections);
            CurrentLayerData = new LayerData();
            if (CurrentMap.exitZones == null)
                CurrentMap.exitZones = new();
            if(CurrentMap.cables == null) 
                CurrentMap.cables = new();
            CurrentObjectCollection = new ObjectCollection
            {
                CurrentProps = new ObservableCollection<Prop>(CurrentMap.props),
                CurrentWalls = new ObservableCollection<Wall>(CurrentMap.walls),
                CurrentNPCs = new ObservableCollection<NPC>(CurrentMap.npcs),
                CurrentPathPoints = new ObservableCollection<PathPoint>(CurrentMap.pathPoints),
                CurrentMiscs = new ObservableCollection<Misc>(CurrentMap.miscs),
                CurrentFloors = new ObservableCollection<ObservableCollection<Floor>>(FlattenFloors(CurrentMap.floors)),
                CurrentDoors = new ObservableCollection<Door>(CurrentMap.doors),
                CurrentLoots = new ObservableCollection<Loot>(CurrentMap.loots),
                CurrentExitZones = new ObservableCollection<ExitZone>(CurrentMap.exitZones),
                CurrentCables = CableViewModel.CableViewModelFactory(CurrentMap.cables)
            };
            PlaceObjectPreviewData = new PlaceObjectPreviewData();
            CurrentEditingInteractions = new(CurrentObjectCollection, CurrentSelections, CurrentMapProperties, PlaceObjectPreviewData);
            CurrentEditingInteractions.AttachAllPathPointHandlers();
            AttachButtonsToCables();
            CurrentSelections.CurrentTileSet = CurrentMapProperties.Tileset;
            CurrentSelections.SelectedTextureType = TextureType.All;
        }

        private void ChangeTileset(object sender, EventArgs e)
        {
            CurrentSelections.CurrentTileSet = CurrentMapProperties.Tileset;
            CurrentSelections.GetFilteredTextureSet(CurrentSelections.SelectedTextureType, CurrentMapProperties.Tileset);
            foreach(Wall wall in CurrentObjectCollection.CurrentWalls)
            {
                wall.Texture1 = ValidateTexture(wall.Texture1, TextureType.Wall, CurrentMapProperties.Tileset, true);
                wall.Texture2 = ValidateTexture(wall.Texture2, TextureType.Wall, CurrentMapProperties.Tileset, true);
            }
            foreach(Prop prop in CurrentObjectCollection.CurrentProps)
            {
                prop.PropTexture = ValidateTexture(prop.PropTexture, TextureType.Prop, CurrentMapProperties.Tileset, true);
            }
            foreach(Loot loot in CurrentObjectCollection.CurrentLoots)
            {
                loot.Texture = ValidateTexture(loot.Texture, TextureType.Loot, CurrentMapProperties.Tileset, true);
            }
            foreach(Door door in CurrentObjectCollection.CurrentDoors)
            {
                door.Texture1 = ValidateTexture(door.Texture1, TextureType.Door, CurrentMapProperties.Tileset, true);
            }
            foreach(var floorRow in CurrentObjectCollection.CurrentFloors)
            {
                foreach(Floor floor in floorRow)
                {
                    floor.Texture1 = ValidateTexture(floor.Texture1, TextureType.Floor, CurrentMapProperties.Tileset, true);
                }
            }
        }

        public void UpdateFloorOpacities(object sender, EventArgs e)
        {
            foreach(var floorRow in CurrentObjectCollection.CurrentFloors)
            {
                foreach (var floor in floorRow)
                {
                    floor.SetOpacity(CurrentMapProperties.IsApartment);
                }
            }
        }

        private void AttachButtonsToCables()
        {
            foreach (CableViewModel cableViewModel in CurrentObjectCollection.CurrentCables)
            {
                SnapCoordinate cableFirstNode = cableViewModel.Coordinates[0];
                Func<Prop, bool> predicate = (x) => x.Coordinates.SnappedXPos == cableFirstNode.SnappedXPos && x.Coordinates.SnappedYPos == cableFirstNode.SnappedYPos;
                Prop attachProp = CurrentObjectCollection.CurrentProps.FirstOrDefault(predicate);
                cableViewModel.StartButton = attachProp;
            }
        }

        internal void ShiftObjects(int northOffset, int eastOffset, int westOffset, int southOffset)
        {
            //Man-made horrors beyond comprehension lay here
            CurrentObjectCollection.CurrentFloors = new ObservableCollection<ObservableCollection<Floor>>(FlattenFloors(CurrentMap.floors));
            CurrentViewportData.ViewOffsetX = CurrentMapProperties.Width / -2;
            CurrentViewportData.ViewOffsetY = CurrentMapProperties.Height / -2;
            foreach(Prop prop in CurrentObjectCollection.CurrentProps)
                ShiftObjectCoordinates(prop.Coordinates, northOffset, eastOffset, westOffset, southOffset);
            foreach(PathPoint pathPoint in  CurrentObjectCollection.CurrentPathPoints)
                ShiftObjectCoordinates(pathPoint.Coordinates, northOffset, eastOffset, westOffset, southOffset);
            foreach(Misc misc in CurrentObjectCollection.CurrentMiscs)
                ShiftObjectCoordinates(misc.Coordinates, northOffset, eastOffset, westOffset, southOffset);
            foreach(NPC nPC in CurrentObjectCollection.CurrentNPCs)
                ShiftObjectCoordinates(nPC.Coordinates, northOffset, eastOffset, westOffset, southOffset);
            foreach(Loot loot in CurrentObjectCollection.CurrentLoots)
                ShiftObjectCoordinates(loot.Coordinates, northOffset, eastOffset, westOffset, southOffset);
            foreach (Wall wall in CurrentObjectCollection.CurrentWalls)
            {
                ShiftObjectCoordinates(wall.Point1, northOffset, eastOffset, westOffset, southOffset);
                ShiftObjectCoordinates(wall.Point2, northOffset, eastOffset, westOffset, southOffset);
            }
            foreach(Door door in CurrentObjectCollection.CurrentDoors)
            {
                ShiftObjectCoordinates(door.Point1, northOffset, eastOffset, westOffset, southOffset);
                ShiftObjectCoordinates(door.Point2, northOffset, eastOffset, westOffset, southOffset);
            }
            foreach(CableViewModel cableViewModel in CurrentObjectCollection.CurrentCables)
            {
                foreach(SnapCoordinate snapCoordinate in cableViewModel.Coordinates)
                {
                    ShiftObjectCoordinates(snapCoordinate, northOffset, eastOffset,westOffset, southOffset);
                }
                //Stupid way to force an update
                int lastElement = cableViewModel.Coordinates.Count - 1;
                SnapCoordinate lastCoordinate = cableViewModel.Coordinates[lastElement];
                cableViewModel.Coordinates.Remove(lastCoordinate);
                cableViewModel.Coordinates.Add(lastCoordinate);
            }
            foreach(ExitZone exitZone in CurrentObjectCollection.CurrentExitZones)
            {
                ShiftObjectCoordinates(exitZone.Point1, northOffset, eastOffset, westOffset, southOffset);
                ShiftObjectCoordinates(exitZone.Point2, northOffset, eastOffset, westOffset, southOffset);
                ShiftObjectCoordinates(exitZone.Point3, northOffset, eastOffset, westOffset, southOffset);
                ShiftObjectCoordinates(exitZone.Point4, northOffset, eastOffset, westOffset, southOffset);
            }
        }

        [RelayCommand]
        public void SelectTool(Tools tool)
        {
            PlaceObjectPreviewData.IsTwoPointVisible = false;
            PlaceObjectPreviewData.IsSinglePointVisible = false;
            PlaceObjectPreviewData.PreviewTexture = null;
            if (CurrentSelections.SelectedTool != tool)
            {
                CurrentSelections.SelectedTool = tool;
            }
            else { CurrentSelections.SelectedTool = Tools.None;  }
            switch (CurrentSelections.SelectedTool)
            {
                case Tools.AddWall:
                    CurrentSelections.SelectedTextureType = TextureType.Wall;
                    PlaceObjectPreviewData.IsTwoPointVisible = true;
                    break;
                case Tools.AddProp:
                    CurrentSelections.SelectedTextureType = TextureType.Prop;
                    PlaceObjectPreviewData.IsSinglePointVisible = true;
                    PlaceObjectPreviewData.PreviewTexture = ValidateTexture(CurrentSelections.SelectedTexture, TextureType.Prop, CurrentSelections.CurrentTileSet, true);
                    break;
                case Tools.AddLoot:
                    CurrentSelections.SelectedTextureType = TextureType.Loot;
                    PlaceObjectPreviewData.IsSinglePointVisible = true;
                    PlaceObjectPreviewData.PreviewTexture = ValidateTexture(CurrentSelections.SelectedTexture, TextureType.Loot, CurrentSelections.CurrentTileSet, true);
                    break;
                case Tools.ChangeFloor:
                    CurrentSelections.SelectedTextureType = TextureType.Floor;
                    break;
                case Tools.AddMisc:
                    PlaceObjectPreviewData.IsSinglePointVisible = true;
                    PlaceObjectPreviewData.PreviewTexture = @"/Resources/MiscTextures/Key.png";
                    break;
                case Tools.AddPathPoint:
                    PlaceObjectPreviewData.IsSinglePointVisible = true;
                    PlaceObjectPreviewData.PreviewTexture = @"/Resources/MiscTextures/Path.png";
                    break;
                case Tools.AddNPC:
                    PlaceObjectPreviewData.IsSinglePointVisible = true;
                    PlaceObjectPreviewData.PreviewTexture = @"/Resources/NPCTextures/Guard.png";
                    break;
                case Tools.AddDoor:
                    CurrentSelections.SelectedTextureType = TextureType.Door;
                    PlaceObjectPreviewData.IsTwoPointVisible = true;
                    break;
            }
        }

        public void ClickEmpty(Coordinate placementPos)
        {
            if(CurrentViewportData.MiddleMouseHold)
            {
                MoveMouse(placementPos);
                return;
            }
            if(PlaceObjectPreviewData.IsTwoPointVisible || CurrentSelections.SelectedTool == Tools.ChangeFloor)
            {
                PlaceObjectPreviewData.IsDragging = true;
                MoveMouse(placementPos);
                return;
            }
            double unsnappedX = (placementPos.XPos - CurrentViewportData.CameraX) / (float)CurrentViewportData.ZoomX;
            double unsnappedY = (placementPos.YPos + CurrentViewportData.CameraY) / (float)CurrentViewportData.ZoomX;
            placementPos = new((float)unsnappedX, (float)unsnappedY);
            CurrentEditingInteractions.HandleClickEmpty(placementPos);
        }

        public void MiddleMouse()
        {
            CurrentViewportData.MiddleMouseHold = true;
        }

        public void MoveMouse(Coordinate mousePos)
        {
            if(CurrentViewportData.MiddleMouseHold)
            {
                double unsnappedX = (mousePos.XPos - CurrentViewportData.CameraX) / (float)CurrentViewportData.ZoomX;
                double unsnappedY = (mousePos.YPos + CurrentViewportData.CameraY) / (float)CurrentViewportData.ZoomX;
                SnapCoordinate snapCoordinate = SnapCoordinate.UnsnappedCoordinateFactory((float)unsnappedX, (float)unsnappedY);
                if (CurrentViewportData.LastCoordinate is null)
                {
                    CurrentViewportData.LastCoordinate = snapCoordinate;
                    return;
                }
                double deltaX = CurrentViewportData.LastCoordinate.SnappedXPos - snapCoordinate.SnappedXPos;
                double deltaY = CurrentViewportData.LastCoordinate.SnappedYPos - snapCoordinate.SnappedYPos;
                deltaX *= -3;
                deltaY *= 3;
                //Speed cap
                //if(deltaX > 2)
                //    deltaX = 2;
                //if(deltaY > 2) 
                //    deltaY = 2;
                CurrentViewportData.ViewportMoveAction(deltaX, deltaY);
            }
            if (CurrentSelections.SelectedTool == Tools.ChangeFloor && PlaceObjectPreviewData.IsDragging)
            {
                double unsnappedX = (mousePos.XPos - CurrentViewportData.CameraX) / (float)CurrentViewportData.ZoomX;
                double unsnappedY = (mousePos.YPos + CurrentViewportData.CameraY) / (float)CurrentViewportData.ZoomX;
                double snappedX = Math.Floor(unsnappedX / 64);
                double snappedY = Math.Floor(unsnappedY / 64);
                SnapCoordinate snapCoordinate = new((float)snappedX, (float)snappedY);
                SetFloor(snapCoordinate);
            }
            if (PlaceObjectPreviewData.IsTwoPointVisible)
            {
                double unsnappedX = (mousePos.XPos - CurrentViewportData.CameraX) / (float)CurrentViewportData.ZoomX;
                double unsnappedY = (mousePos.YPos + CurrentViewportData.CameraY) / (float)CurrentViewportData.ZoomX;
                SnapCoordinate snapCoordinate = SnapCoordinate.UnsnappedCoordinateFactory((float)unsnappedX, (float)unsnappedY);
                PlaceObjectPreviewData.HandleTwoPointMouseMove(snapCoordinate);
            }
            if(PlaceObjectPreviewData.IsSinglePointVisible)
            {
                double unsnappedX = (mousePos.XPos - CurrentViewportData.CameraX) / (float)CurrentViewportData.ZoomX;
                double unsnappedY = (mousePos.YPos + CurrentViewportData.CameraY) / (float)CurrentViewportData.ZoomX;
                SnapCoordinate snapCoordinate = SnapCoordinate.UnsnappedCoordinateFactory((float)unsnappedX, (float)unsnappedY);
                PlaceObjectPreviewData.HandleSinglePointMouseMove(snapCoordinate);
            }
        }

        public void SetFloor(SnapCoordinate position)
        {
            int column = (int)position.SnappedYPos;
            int row = (int)position.SnappedXPos;
            //Height Snapped and divided in two to get it into a positive int
            column += CurrentMap.mapProperties.Height / 128;
            row += CurrentMap.mapProperties.Width / 128;
            if (column < 0 || row < 0)
                return;
            if (CurrentObjectCollection.CurrentFloors.Count < row + 1)
                return;
            if (CurrentObjectCollection.CurrentFloors[0].Count < column + 1)
                return;
            Floor floor = CurrentObjectCollection.CurrentFloors[row].ElementAt(column);
            string validFloorTexture = ValidateTexture(CurrentSelections.SelectedTexture, TextureType.Floor, CurrentMapProperties.Tileset, false);
            if (CurrentSelections.SelectedTexture != validFloorTexture)
            {
                SystemSounds.Exclamation.Play();
                return;
            }
            floor.Texture1 = CurrentSelections.SelectedTexture;
            floor.SetOpacity(CurrentMapProperties.IsApartment);
        }

        [RelayCommand]
        public void ReleaseMouse()
        {
            if (CurrentViewportData.MiddleMouseHold)
            {
                CurrentViewportData.MiddleMouseHold = false;
                CurrentViewportData.LastCoordinate = null;
            }
            if (CurrentSelections.SelectedTool == Tools.ChangeFloor)
            {
                PlaceObjectPreviewData.IsDragging = false;
            }
            if (!PlaceObjectPreviewData.IsTwoPointVisible)
                return;
            SnapCoordinate startCoordinate = new(PlaceObjectPreviewData.StartCoordinate.SnappedXPos, PlaceObjectPreviewData.StartCoordinate.SnappedYPos);
            SnapCoordinate endCoordinate = new(PlaceObjectPreviewData.EndCoordinate.SnappedXPos, PlaceObjectPreviewData.EndCoordinate.SnappedYPos);
            if (startCoordinate.XPos == endCoordinate.XPos && startCoordinate.YPos == endCoordinate.YPos)
            {
                PlaceObjectPreviewData.IsDragging = false;
                return;
            }
            if (CurrentSelections.SelectedTool == Tools.AddWall)
            {
                string validWallTexture = ValidateTexture(CurrentSelections.SelectedTexture, TextureType.Wall, CurrentMapProperties.Tileset, true);
                Wall wall = new Wall(startCoordinate, endCoordinate, Wall.WallType.Normal, validWallTexture, validWallTexture);
                CurrentObjectCollection.CurrentWalls.Add(wall);
                if (UserSettings.Instance.AutoSelect)
                {
                    CurrentEditingInteractions.SelectObject(wall);
                }
            }
            else
            {
                string validDoorTexture = ValidateTexture(CurrentSelections.SelectedTexture, TextureType.Door, CurrentMapProperties.Tileset, true);
                Door door = new Door(startCoordinate, endCoordinate, CurrentSelections.SelectedTexture, false, false, false);
                CurrentObjectCollection.CurrentDoors.Add(door);
                if (UserSettings.Instance.AutoSelect)
                {
                    CurrentEditingInteractions.SelectObject(door);
                }
            }
            PlaceObjectPreviewData.StartCoordinate.SnappedXPos = endCoordinate.SnappedXPos;
            PlaceObjectPreviewData.StartCoordinate.SnappedYPos = endCoordinate.SnappedYPos;
            PlaceObjectPreviewData.IsDragging = false;
        }

        [RelayCommand]
        public void OpenProperties()
        {
            MapPropertiesWindow mapPropertiesWindow = new(CurrentMapProperties, CurrentSelections);
            mapPropertiesWindow.Show();
        }

        [RelayCommand]
        public void OpenObjectList()
        {
            ObjectList objectListWindow = new(CurrentObjectCollection, CurrentSelections);
            objectListWindow.Show();
        }

        [RelayCommand]
        public void NewProjectDialog()
        {
            CreateMap createMap = new CreateMap();
            createMap.Show();
        }

        public bool CheckForChanges()
        {
            string mapFileString = File.ReadAllText(FileName);
            string currentMapString = JsonMapParse.GetMapJson(CurrentMap);
            if(mapFileString == currentMapString)
            {
                return false;
            }
            else return true;
        }

        [RelayCommand]
        internal void Save(bool saveNewFile)
        {
            CurrentMap.walls = CurrentObjectCollection.CurrentWalls.ToList();
            CurrentMap.doors = CurrentObjectCollection.CurrentDoors.ToList();
            CurrentMap.props = CurrentObjectCollection.CurrentProps.ToList();
            CurrentMap.pathPoints = CurrentObjectCollection.CurrentPathPoints.ToList();
            CurrentMap.npcs = CurrentObjectCollection.CurrentNPCs.ToList();
            CurrentMap.miscs = CurrentObjectCollection.CurrentMiscs.ToList();
            CurrentMap.loots = CurrentObjectCollection.CurrentLoots.ToList();
            CurrentMap.floors = SaveFloor();
            CurrentMap.exitZones = CurrentObjectCollection.CurrentExitZones.ToList();
            CurrentMap.cables = CableViewModel.ModelCablesFactory(CurrentObjectCollection.CurrentCables);
            if(saveNewFile)
            {
                FileDialogService fileDialogService = new FileDialogService();
                FileName = fileDialogService.SaveFileDialog("BobMapper Map File (.bobmap)|*.bobmap",
                    ".bobmap", $"{CurrentMap.mapProperties.Name}.bobmap");
            }
            JsonMapParse.SaveData(CurrentMap, FileName);
        }

        private Floor[][] SaveFloor()
        {
            Floor[][] jaggedFloor = new Floor[CurrentObjectCollection.CurrentFloors.Count][];
            for (int i = 0; i < CurrentObjectCollection.CurrentFloors.Count; i++)
            {
                var currentColumn = CurrentObjectCollection.CurrentFloors[i];
                Floor[] floorRow = new Floor[currentColumn.Count];
                for (int j = 0; j < currentColumn.Count; j++)
                {
                    floorRow[j] = currentColumn[j];
                }
                jaggedFloor[i] = floorRow;
            }
            return jaggedFloor;
        }

        [RelayCommand]
        internal void Compile()
        {
            string msgboxtext = "This option has been depricated. New features, such as apartment levels, cannot be generated with it. Continue?";
            var result = MessageBox.Show(msgboxtext, "Warning", MessageBoxButton.YesNo, MessageBoxImage.Exclamation);
            if (result != MessageBoxResult.Yes)
            {
                return;
            }
            CurrentMap.floors = SaveFloor();
            FileDialogService fileDialogService = new FileDialogService();
            string compileFilePath = fileDialogService.SaveFileDialog("Compiled map (*.lev)|*.lev", ".lev", $"{CurrentMapProperties.Name}.lev");
            if (string.IsNullOrEmpty(compileFilePath))
            {
                return;
            }
            Compiler.Compiler compiler = new Compiler.Compiler();
            compiler.Compile(CurrentMap);
            File.Delete(compileFilePath);
            File.WriteAllBytes(compileFilePath, compiler.output.ToArray());
            Process.Start("explorer.exe", $"/select,\"{compileFilePath}\"");
        }

        [RelayCommand]
        internal void Inject(bool buildApk)
        {
            Save(false);
            InjectorPrompt injectorPrompt = new InjectorPrompt();
            injectorPrompt.Show();
            EventHandler<LevelInjectPromptEventArgs> injectionPromptComplete = null!;
            injectionPromptComplete = (sender, e) =>
            {
                string tempLevFile = Path.GetTempFileName();
                Compiler.Compiler compiler = new();
                compiler.Compile(CurrentMap);
                File.Delete(tempLevFile);
                File.WriteAllBytes(tempLevFile, compiler.output.ToArray());
                string filter = "resources.dat|resources.dat|Moddable Robbery Bob 1.zip|Moddable Robbery Bob 1.zip|All files (*.*)|*.*";
                if(buildApk)
                {
                    filter = "Moddable Robbery Bob 1.zip|Moddable Robbery Bob 1.zip|All files (*.*)|*.*";
                }
                FileDialogService fileDialogService = new FileDialogService();
                string destination = fileDialogService.LoadFileDialog(filter);
                if(string.IsNullOrEmpty(destination))
                    return;
                Injector injector = new(destination, tempLevFile, CurrentMapProperties, buildApk, false, e.Chapter, e.Level);
                if (!injector.Success)
                {
                    MessageBox.Show("Something went wrong during injection. Make sure you selected the right file. If this problem presists with the right file selected, contact the developer.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                injectorPrompt.ConfirmationComplete -= injectionPromptComplete;
            };
            injectorPrompt.ConfirmationComplete += injectionPromptComplete;
        }

        [RelayCommand]
        internal void SteamInject()
        {
            if(string.IsNullOrEmpty(UserSettings.Instance.SteamResourcesDirectory))
            {
                MessageBox.Show("To Inject to Steam, please set the Steam directory in Prefrences", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            Save(false);
            InjectorPrompt injectorPrompt = new InjectorPrompt();
            injectorPrompt.Show();
            EventHandler<LevelInjectPromptEventArgs> injectionPromptComplete = null!;
            injectionPromptComplete = (sender, e) =>
            {
                string tempLevFile = Path.GetTempFileName();
                Compiler.Compiler compiler = new();
                compiler.Compile(CurrentMap);
                File.WriteAllBytes(tempLevFile, compiler.output.ToArray());
                string destination = UserSettings.Instance.SteamResourcesDirectory;
                Injector injector = new(destination, tempLevFile, CurrentMapProperties, false, true, e.Chapter, e.Level);
                if(!injector.Success)
                {
                    MessageBox.Show("Something went wrong during injection. Make sure you selected the right file. If this problem presists with the right file selected, contact the developer.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                injectorPrompt.ConfirmationComplete -= injectionPromptComplete;
            };
            injectorPrompt.ConfirmationComplete += injectionPromptComplete;
        }
    }
}
