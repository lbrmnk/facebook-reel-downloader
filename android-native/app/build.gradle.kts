plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
}

android {
    namespace = "cz.lbrmnk.reelpocket"
    compileSdk = 35

    defaultConfig {
        applicationId = "cz.lbrmnk.reelpocket.native"
        minSdk = 23
        targetSdk = 35
        versionCode = 1
        versionName = "1.0"
    }
}
