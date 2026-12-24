package dev.taxi.driver

import android.Manifest
import android.content.pm.PackageManager
import android.os.Build
import io.flutter.embedding.android.FlutterActivity
import io.flutter.embedding.engine.FlutterEngine
import io.flutter.plugin.common.MethodChannel
import org.maplibre.android.log.Logger

/** The Android side of `lib/location/driver_phone.dart`. */
class MainActivity : FlutterActivity() {
    private var question: MethodChannel.Result? = null

    override fun configureFlutterEngine(flutterEngine: FlutterEngine) {
        super.configureFlutterEngine(flutterEngine)
        // The map library writes the tiles that it could not load, and a tile is a place.
        Logger.setVerbosity(Logger.NONE)
        MethodChannel(flutterEngine.dartExecutor.binaryMessenger, "dev.taxi.driver/phone")
            .setMethodCallHandler { call, result ->
                when (call.method) {
                    "ask_for_notifications" -> askForNotifications(result)
                    "go_to_back" -> {
                        moveTaskToBack(true)
                        result.success(null)
                    }
                    else -> result.notImplemented()
                }
            }
    }

    /** Android shows its question at most twice. After that it answers by itself. */
    private fun askForNotifications(result: MethodChannel.Result) {
        val permission = Manifest.permission.POST_NOTIFICATIONS
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.TIRAMISU ||
            checkSelfPermission(permission) == PackageManager.PERMISSION_GRANTED
        ) {
            result.success(null)
            return
        }
        question?.success(null)
        question = result
        requestPermissions(arrayOf(permission), QUESTION)
    }

    override fun onRequestPermissionsResult(
        requestCode: Int,
        permissions: Array<out String>,
        grantResults: IntArray,
    ) {
        super.onRequestPermissionsResult(requestCode, permissions, grantResults)
        if (requestCode == QUESTION) {
            question?.success(null)
            question = null
        }
    }

    private companion object {
        const val QUESTION = 9
    }
}
