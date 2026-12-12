using System;
using System.ComponentModel;
using System.Text.Json.Serialization;

namespace BobMapper.Model.MapObjects
{
    public class Misc : INotifyPropertyChanged, ISinglePointObject
    {
        public enum MiscObjects
        {
            Spawn = 2,
            MainLoot = 7,
            Key = 8,
            DisguisePoint = 11,
            SoundPoint = 12,
        }

        [JsonIgnore]
        public static Array MiscTypeValues => Enum.GetValues(typeof(MiscObjects));

        private MiscObjects type;

        public MiscObjects Type
        {
            get { return type; }
            set { type = value; Rotation = rotation; SetMiscTexture(); 
            }
        }

        

        public SnapCoordinate Coordinates { get; set; }

        public Misc(SnapCoordinate coordinates, MiscObjects type)
        {
            Coordinates = coordinates;
            Type = type;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private string texture;

        private void SetMiscTexture()
        {
            switch(Type)
            {
                case MiscObjects.Spawn:
                    Texture = "/Resources/MiscTextures/BobSpawn.png";
                    break;
                case MiscObjects.Key:
                    Texture = "/Resources/MiscTextures/Key.png";
                    break;
                case MiscObjects.DisguisePoint:
                    Texture = "/Resources/MiscTextures/DisguisePoint.png";
                    break;
                case MiscObjects.MainLoot:
                    Texture = "/Resources/MiscTextures/MainLoot.png";
                    break;
                case MiscObjects.SoundPoint:
                    Texture = "/Resources/MiscTextures/SoundPoint.png";
                    break;
            }
        }

        [JsonIgnore]
        public string Texture
        {
            get { return texture; }
            set { texture = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Texture))); }
        }

        private float rotation;

        public float Rotation
        {
            get { return rotation; }
            set
            {
                if (Type == MiscObjects.Spawn)
                {
                    rotation = value;
                }
                else { rotation = 0; }
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Rotation)));

            }
        }
    }
}
