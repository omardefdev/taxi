plugins {
    id("com.android.application")
    // The Flutter Gradle Plugin must be applied after the Android and Kotlin Gradle plugins.
    id("dev.flutter.flutter-gradle-plugin")
}

android {
    namespace = "dev.taxi.rider"
    compileSdk = flutter.compileSdkVersion
    ndkVersion = flutter.ndkVersion

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }

    defaultConfig {
        // Provisional. The final identifier follows the name of the app (Q-43).
        applicationId = "dev.taxi.rider"
        // Android 8.0 (N-36, the default of Q-15).
        minSdk = 26
        targetSdk = flutter.targetSdkVersion
        // Uses the version code from pubspec.yaml. When using split APKs, 1000 * ABI_VERSION
        // is added automatically by Flutter. (https://developer.android.com/studio/build/configure-apk-splits#configure-APK-versions)
        // You can force using the value of versionCode by specifying the `-P force-version-code-ignoring-abi=true`
        // flag during build.
        versionCode = flutter.versionCode
        versionName = flutter.versionName
    }

    buildTypes {
        release {
            // The debug keys, so that `flutter run --release` works. The signing keys come before PLAN-44.
            signingConfig = signingConfigs.getByName("debug")
        }
    }
}

kotlin {
    compilerOptions {
        jvmTarget = org.jetbrains.kotlin.gradle.dsl.JvmTarget.JVM_17
    }
}

flutter {
    source = "../.."
}

// The rider app holds no part of Google Play services (PLAN-12). The package of the location brings one, and
// without it the package asks Android itself.
configurations.configureEach {
    exclude(group = "com.google.android.gms")
}

dependencies {
    // MainActivity switches the log of the map library off. The package maplibre_gl brings the library
    // itself, in this version.
    compileOnly("org.maplibre.gl:android-sdk-opengl:13.7.1")
}

// The app of the test environment (PLAN-13 section 3.12): the same code with an identifier, a name and an
// icon of its own, so that it stands beside the other build. Only a release build becomes one.
if (project.hasProperty("testApp")) {
    android.defaultConfig.applicationIdSuffix = ".test"
    android.sourceSets.getByName("release").res.srcDir("src/testApp/res")
}

// The stage apk (tools/ci.py) checks the manifest of the release beside the one of the debug build.
if (project.hasProperty("releaseManifest")) {
    tasks.matching { it.name == "assembleDebug" }.configureEach {
        dependsOn("processReleaseManifest")
    }
}
