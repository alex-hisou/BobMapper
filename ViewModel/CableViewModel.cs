using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;
using BobMapper.Model.MapObjects;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BobMapper.ViewModel
{
    public class CableViewModel : INotifyPropertyChanged
    {
        private ObservableCollection<SnapCoordinate> coordinates;

        public ObservableCollection<SnapCoordinate> Coordinates
        {
            get { return coordinates; }
            set { coordinates = value; OnPropertyChanged(); }
        }

        private SolidColorBrush colourBrush;

        public SolidColorBrush ColourBrush
        {
            get { return colourBrush; }
            set { colourBrush = value; OnPropertyChanged(); }
        }

        private byte red;

        public byte Red
        {
            get { return red; }
            set { red = value; OnPropertyChanged(); UpdateColour(); }
        }

        private byte green;

        public byte Green
        {
            get { return green; }
            set { green = value; OnPropertyChanged(); UpdateColour(); }
        }

        private byte blue;

        public byte Blue
        {
            get { return blue; }
            set { blue = value; OnPropertyChanged(); UpdateColour(); }
        }

        private int duration;

        public int Duration
        {
            get { return duration; }
            set { duration = value; OnPropertyChanged(); }
        }

        private Prop startButton;

        public Prop StartButton
        {
            get { return startButton; }
            set { startButton = value; }
        }


        private int pointsVersion;
        public int PointsVersion
        {
            get => pointsVersion;
            private set
            {
                pointsVersion = value;
                OnPropertyChanged();
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public CableViewModel(Cable cable)
        {
            StartButton = cable.StartButton;
            Coordinates = new ObservableCollection<SnapCoordinate>(cable.Coordinates);
            BrushConverter converter = new BrushConverter();
            ColourBrush = (SolidColorBrush)converter.ConvertFromString(cable.ColourHex);
            Coordinates.CollectionChanged += (_, _) => PointsVersion++;
            Duration = cable.Duration;
            red = ColourBrush.Color.R;
            green = ColourBrush.Color.G;
            blue = ColourBrush.Color.B;
        }

        public void UpdateColour()
        {
            Color color = new();
            color.A = 255;
            color.R = red;
            color.G = green;
            color.B = blue;
            ColourBrush = new(color);
        }

        public static ObservableCollection<CableViewModel> CableViewModelFactory(List<Cable> cables)
        {
            ObservableCollection<CableViewModel> cableViewModels = new ObservableCollection<CableViewModel>();
            foreach (var cable in cables)
            {
                CableViewModel cableViewModel = new CableViewModel(cable);
                cableViewModels.Add(cableViewModel);
            }
            return cableViewModels;
        }

        public static List<Cable> ModelCablesFactory(ObservableCollection<CableViewModel> cableViewModels)
        {
            List<Cable> cables = new List<Cable>();
            foreach (var cableViewModel in cableViewModels)
            {
                List<SnapCoordinate> coordinates = cableViewModel.Coordinates.ToList();
                Color colour = cableViewModel.ColourBrush.Color;
                string colourHex = $"#{colour.R:X2}{colour.G:X2}{colour.B:X2}";
                Cable cable = new Cable(colourHex, coordinates, cableViewModel.Duration);
                cable.StartButton = cableViewModel.StartButton;
                cables.Add(cable);
            }
            return cables;
        }
    }
}
