// WPF testleri kendi STA iş parçacıklarında; eşzamanlı XAML/tema yüklemesi bazı runner imajlarında kilitleniyor.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
