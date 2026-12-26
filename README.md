# Facebook Reel Downloader
Web UI in HTML/CSS/JS with Node.js, yt-dlp and FFmpeg.

## Deploy
Connect this repository to Render using **New → Blueprint**. Render reads render.yaml and builds the Dockerfile. The service needs a paid always-on instance for reliable downloads.

## Limitations
A hosted server cannot read cookies from the visitor's Chrome session. This version deliberately does not collect Facebook passwords or session cookies; private/login-gated Reels may therefore fail. Use only content you are authorized to download.