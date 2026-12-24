package dev.taxi.rider

import io.flutter.embedding.android.FlutterActivity
import io.flutter.embedding.engine.FlutterEngine
import org.maplibre.android.log.Logger

class MainActivity : FlutterActivity() {
    override fun configureFlutterEngine(flutterEngine: FlutterEngine) {
        super.configureFlutterEngine(flutterEngine)
        // The map library writes the tiles that it could not load, and a tile is a place.
        Logger.setVerbosity(Logger.NONE)
    }
}
