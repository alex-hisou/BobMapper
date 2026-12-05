using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using BobMapper.Model;

namespace BobMapper.View
{
    /// <summary>
    /// Look, the code sucks, but it needs to work
    /// </summary>
    public partial class InjectorPrompt : Window
    {
        Array chapters => Enum.GetValues(typeof(Map.Chapter));

        Array levels = new int[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 };

        public InjectorPrompt()
        {
            InitializeComponent();
            ChapterComboBox.ItemsSource = chapters;
            LevelNumber.ItemsSource = levels;
        }

        public event EventHandler<MapManager.LevelInjectPromptEventArgs> ConfirmationComplete;

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            //What a mouthful
            MapManager.LevelInjectPromptEventArgs eventArgs = new MapManager.LevelInjectPromptEventArgs();
            eventArgs.Chapter = (Map.Chapter)ChapterComboBox.SelectedItem;
            eventArgs.Level = LevelNumber.SelectedIndex + 1;
            ConfirmationComplete?.Invoke(this, eventArgs);
            this.Close();
        }
    }
}
