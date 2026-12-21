using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WpfApp2.Models;
using WpfApp2.ViewModels;

namespace WpfApp2
{
    public partial class MainWindow : Window
    {
        private MainViewModel vm;

        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            vm = viewModel;
            DataContext = vm;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            vm.Save();
            MessageBox.Show(
            "Изменения успешно сохранены!",
            "Сохранение",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
        }

        protected override void OnClosing(
            CancelEventArgs e)
        {
            vm.Save();
            base.OnClosing(e);
        }

    }
}