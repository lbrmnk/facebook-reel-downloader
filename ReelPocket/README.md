# ReelPocket Android
A minimal .NET for Android WebView app. It opens Facebook in an embedded WebView and offers to pass detected direct MP4 URLs to Android DownloadManager.

Build is performed by GitHub Actions. This prototype detects direct MP4 URLs only; Facebook frequently uses segmented HLS/DASH or protected streams, so it will not download every Reel. It does not bypass DRM or access controls.