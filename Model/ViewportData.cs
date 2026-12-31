using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;

namespace BobMapper.Model
{
    internal partial class ViewportData : INotifyPropertyChanged
    {
        private double viewOffsetX;

        public double ViewOffsetX
        {
            get { return viewOffsetX; }
            set { viewOffsetX = value; OnPropertyChanged(); }
        }

        private double viewOffsetY;

        public double ViewOffsetY
        {
            get { return viewOffsetY; }
            set { viewOffsetY = value; OnPropertyChanged(); }
        }

        private double cameraX;

        public double CameraX
        {
            get { return cameraX; }
            set { cameraX = value;
                OnPropertyChanged();
            }
        }

        private double cameraY;

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public double CameraY
        {
            get { return cameraY; }
            set { cameraY = value;
                OnPropertyChanged();
            }
        }

        private double zoomX;

        public double ZoomX
        {
            get { return zoomX; }
            set {
                if (value > 2.5)
                    zoomX = 2.5;
                else if (value < 0.5)
                    zoomX = 0.5;
                else
                    zoomX = value;
                OnPropertyChanged();
            }
        }

        private double zoomY;

        public double ZoomY
        {
            get { return zoomY; }
            set { if(value > -0.5)
                    zoomY = -0.5;
                else if (value < -2.5)
                    zoomY = -2.5;
                else
                zoomY = value;
                OnPropertyChanged();
            }
        }

        private bool middleMouseHold;

        public bool MiddleMouseHold
        {
            get { return middleMouseHold; }
            set { middleMouseHold = value; OnPropertyChanged(); }
        }


        [RelayCommand]
        internal void MoveViewport(string direction)
        {
            switch (direction)
            {
                case "Up":
                    ViewportMoveAction(0, 64);
                    break;
                case "Right":
                    ViewportMoveAction(-64, 0);
                    break;
                case "Down":
                    ViewportMoveAction(0, -64);
                    break;
                case "Left":
                    ViewportMoveAction(64, 0);
                    break;
                case "Reset":
                    CameraX = 0;
                    CameraY = 0;
                    break;
            }
        }

        private SnapCoordinate lastCoordinate;

        public SnapCoordinate LastCoordinate
        {
            get { return lastCoordinate; }
            set { lastCoordinate = value; }
        }


        internal void ViewportMoveAction(double deltaX, double deltaY)
        {
            CameraX += deltaX;
            CameraY += deltaY;
        }

        [RelayCommand]
        internal void ScaleViewport(string direction)
        {
            switch (direction)
            {
                case "In":
                    ZoomX += 0.1;
                    ZoomY -= 0.1;
                    break;
                case "Out":
                    ZoomX -= 0.1;
                    ZoomY += 0.1;
                    break;
                case "Reset":
                    ZoomX = 1;
                    ZoomY = -1;
                    break;
            }
        }

    }
}
