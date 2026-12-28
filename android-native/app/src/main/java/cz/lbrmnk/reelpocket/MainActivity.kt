package cz.lbrmnk.reelpocket

import android.app.Activity
import android.app.DownloadManager
import android.content.Context
import android.content.Intent
import android.graphics.Color
import android.os.Bundle
import android.view.Gravity
import android.webkit.CookieManager
import android.webkit.DownloadListener
import android.webkit.WebChromeClient
import android.webkit.WebResourceRequest
import android.webkit.WebView
import android.webkit.WebViewClient
import android.widget.Button
import android.widget.LinearLayout
import android.widget.TextView
import android.widget.Toast
import android.view.ViewGroup
import java.net.URI
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

class MainActivity : Activity() {
    private lateinit var web: WebView
    private lateinit var status: TextView
    private lateinit var downloadButton: Button
    private var latestVideoUrl: String? = null
    private var latestPageUrl: String = "https://www.facebook.com/"

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        window.statusBarColor = Color.rgb(18, 20, 29)
        buildUi()
        configureWebView()
        handleIncomingShare(intent)
        if (intent?.action != Intent.ACTION_SEND) web.loadUrl("https://www.facebook.com/")
    }

    private fun openFacebookExternally() {
        val uri = android.net.Uri.parse("https://www.facebook.com/")
        val facebookIntent = packageManager.getLaunchIntentForPackage("com.facebook.katana")
        if (facebookIntent != null) {
            facebookIntent.action = Intent.ACTION_VIEW
            facebookIntent.data = uri
            try { startActivity(facebookIntent); status.text = "Facebook otevřen. Otevři Reel a použij Sdílet → ReelPocket."; return } catch (_: Exception) { }
        }
        try { startActivity(Intent(Intent.ACTION_VIEW, uri)); status.text = "Facebook otevřen v prohlížeči. Po otevření Reelu použij Sdílet → ReelPocket." }
        catch (ex: Exception) { status.text = "Facebook se nepodařilo otevřít: " + ex.message }
    }

    private fun handleIncomingShare(intent: Intent?) {
        if (intent?.action != Intent.ACTION_SEND) return
        val shared = intent.getStringExtra(Intent.EXTRA_TEXT)?.trim().orEmpty()
        val link = Regex("https?://\\\\S+").find(shared)?.value?.trimEnd('.', ',', ')', ']')
        if (link.isNullOrBlank()) { status.text = "Sdílený obsah neobsahuje odkaz na Reel."; return }
        latestPageUrl = link
        status.text = "Přijat odkaz na Reel. Přihlášení z Facebooku se mezi aplikacemi nesdílí; odkaz: " + link
        Toast.makeText(this, "Odkaz na Reel přijat", Toast.LENGTH_LONG).show()
    }

    override fun onNewIntent(intent: Intent?) { super.onNewIntent(intent); setIntent(intent); handleIncomingShare(intent) }

    private fun buildUi() {
        val root = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            setBackgroundColor(Color.rgb(18, 20, 29))
        }
        val bar = LinearLayout(this).apply {
            orientation = LinearLayout.HORIZONTAL
            gravity = Gravity.CENTER_VERTICAL
            setPadding(8, 6, 8, 6)
        }
        val back = Button(this).apply {
            text = "‹"
            setOnClickListener { if (web.canGoBack()) web.goBack() }
        }
        val home = Button(this).apply {
            text = "Otevřít Facebook"
            setOnClickListener { openFacebookExternally() }
        }
        downloadButton = Button(this).apply {
            text = "Stáhnout video"
            isEnabled = false
            setOnClickListener { downloadLatest() }
        }
        bar.addView(back, LinearLayout.LayoutParams(52, 48))
        bar.addView(home, LinearLayout.LayoutParams(0, 48, 1f))
        bar.addView(downloadButton, LinearLayout.LayoutParams(
            ViewGroup.LayoutParams.WRAP_CONTENT, 48
        ))
        status = TextView(this).apply {
            text = "Přihlášení proběhne ve Facebook aplikaci nebo prohlížeči. Pak Reel sdílej do ReelPocket."
            textSize = 13f
            setTextColor(Color.rgb(220, 222, 232))
            setPadding(14, 8, 14, 8)
        }
        web = WebView(this)
        root.addView(bar)
        root.addView(status)
        root.addView(web, LinearLayout.LayoutParams(
            ViewGroup.LayoutParams.MATCH_PARENT, 0, 1f
        ))
        setContentView(root)
    }

    @Suppress("SetJavaScriptEnabled")
    private fun configureWebView() {
        web.settings.javaScriptEnabled = true
        web.settings.domStorageEnabled = true
        web.settings.mediaPlaybackRequiresUserGesture = true
        CookieManager.getInstance().setAcceptCookie(true)
        CookieManager.getInstance().setAcceptThirdPartyCookies(web, true)

        web.webViewClient = object : WebViewClient() {
            override fun onPageStarted(view: WebView?, url: String?, favicon: android.graphics.Bitmap?) {
                if (!url.isNullOrBlank()) latestPageUrl = url
                super.onPageStarted(view, url, favicon)
            }

            override fun shouldInterceptRequest(view: WebView?, request: WebResourceRequest?): android.webkit.WebResourceResponse? {
                val url = request?.url?.toString()
                if (url != null && url.contains(".mp4", ignoreCase = true)) {
                    runOnUiThread { onMediaFound(url) }
                }
                return super.shouldInterceptRequest(view, request)
            }
        }
        web.webChromeClient = WebChromeClient()
        web.setDownloadListener(DownloadListener { url, _, _, mime, _ ->
            if (!url.isNullOrBlank()) onMediaFound(url, mime)
        })
    }

    private fun onMediaFound(url: String, mime: String? = null) {
        val valid = runCatching { URI(url).scheme == "https" }.getOrDefault(false)
        val isMp4 = url.contains(".mp4", ignoreCase = true) ||
            mime.equals("video/mp4", ignoreCase = true)
        if (!valid || !isMp4) return
        latestVideoUrl = url
        runOnUiThread {
            status.text = "Našel jsem přímý MP4 stream. Pokud je dostupný a nechráněný, můžeš ho uložit."
            downloadButton.isEnabled = true
        }
    }

    private fun downloadLatest() {
        val url = latestVideoUrl ?: return
        try {
            val request = DownloadManager.Request(android.net.Uri.parse(url)).apply {
                setTitle("Facebook Reel")
                setDescription("Ukládám video do telefonu…")
                setMimeType("video/mp4")
                setNotificationVisibility(DownloadManager.Request.VISIBILITY_VISIBLE_NOTIFY_COMPLETED)
                setDestinationInExternalPublicDir(
                    android.os.Environment.DIRECTORY_DOWNLOADS,
                    "Facebook-Reel-${SimpleDateFormat("yyyyMMdd-HHmmss", Locale.US).format(Date())}.mp4"
                )
                val cookies = CookieManager.getInstance().getCookie(latestPageUrl)
                if (!cookies.isNullOrEmpty()) addRequestHeader("Cookie", cookies)
                addRequestHeader("User-Agent", web.settings.userAgentString)
                addRequestHeader("Referer", latestPageUrl)
            }
            val manager = getSystemService(Context.DOWNLOAD_SERVICE) as DownloadManager
            manager.enqueue(request)
            status.text = "Stahování předáno Androidu. Průběh najdeš v oznámeních."
        } catch (ex: Exception) {
            status.text = "Stažení se nepodařilo: ${ex.message}"
        }
    }

    @Deprecated("Deprecated in Android API")
    override fun onBackPressed() {
        if (::web.isInitialized && web.canGoBack()) web.goBack() else super.onBackPressed()
    }

    override fun onDestroy() {
        if (::web.isInitialized) web.destroy()
        super.onDestroy()
    }
}
