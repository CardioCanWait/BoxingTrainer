"""Regression tests exercise the Huawei build gate against generated artifact fixtures."""
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

SCRIPT = Path(__file__).with_name('validate-huawei-artifacts.py')


class HuaweiArtifactTests(unittest.TestCase):
    def run_gate(self, packages=(), manifest=None, android=True, broken_assets=False):
        with tempfile.TemporaryDirectory() as directory:
            assets = Path(directory, 'project.assets.json')
            merged = Path(directory, 'AndroidManifest.xml')
            targets = {'net10.0-ios26.0': {'Xamarin.Firebase.iOS.Core/1.0': {'type': 'package'}}}
            if android:
                targets['net10.0-android36.0'] = {p + '/1.0': {'type': 'package'} for p in packages}
                targets['net10.0-android36.0/android-arm64'] = targets['net10.0-android36.0']
            assets.write_text('invalid' if broken_assets else json.dumps({'targets': targets}))
            merged.write_text(manifest or '<manifest xmlns:android="http://schemas.android.com/apk/res/android"><application /></manifest>')
            return subprocess.run([sys.executable, str(SCRIPT), '--assets', str(assets), '--manifest', str(merged)], capture_output=True, text=True)

    def test_allows_androidx_huawei_and_ios_only_firebase(self):
        result = self.run_gate(['Xamarin.AndroidX.Core', 'Xamarin.Google.Android.Material', 'Huawei.Hms.Ads.Lite'])
        self.assertEqual(result.returncode, 0, result.stderr)

    def test_allows_agc_remote_config_packages(self):
        result = self.run_gate(['Huawei.Agconnect.Remoteconfig', 'Huawei.Agconnect.AgconnectCore', 'CardioCanWait.Foundation.RemoteConfig.Huawei.Android'])
        self.assertEqual(result.returncode, 0, result.stderr)

    def test_rejects_transitive_google_and_firebase_packages(self):
        for package in ['Xamarin.GooglePlayServices.Location', 'Xamarin.GooglePlayServices.Base', 'Xamarin.Firebase.Analytics', 'CardioCanWait.Foundation.Telemetry.Firebase.Android']:
            with self.subTest(package=package):
                result = self.run_gate([package])
                self.assertNotEqual(result.returncode, 0)
                self.assertIn(package, result.stderr)

    def test_checks_merged_components_permissions_and_metadata(self):
        for element in ['<activity android:name="com.google.android.gms.common.api.GoogleApiActivity" />', '<meta-data android:name="com.google.android.gms.version" />', '<provider android:name="com.google.firebase.provider.FirebaseInitProvider" />', '<uses-permission android:name="com.google.android.c2dm.permission.RECEIVE" />']:
            with self.subTest(element=element):
                result = self.run_gate(manifest='<manifest xmlns:android="http://schemas.android.com/apk/res/android"><application>' + element + '</application></manifest>')
                self.assertNotEqual(result.returncode, 0)
                self.assertIn('manifest', result.stderr)

    def test_missing_android_target_fails_closed(self):
        result = self.run_gate(android=False)
        self.assertNotEqual(result.returncode, 0)
        self.assertIn('Android', result.stderr)

    def test_malformed_assets_fails_closed(self):
        result = self.run_gate(broken_assets=True)
        self.assertNotEqual(result.returncode, 0)

    def test_malformed_manifest_fails_closed(self):
        result = self.run_gate(manifest='<manifest>')
        self.assertNotEqual(result.returncode, 0)

    def test_missing_artifacts_fail_closed(self):
        result = subprocess.run([sys.executable, str(SCRIPT), '--assets', '/nonexistent/assets.json', '--manifest', '/nonexistent/AndroidManifest.xml'], capture_output=True, text=True)
        self.assertNotEqual(result.returncode, 0)


if __name__ == '__main__':
    unittest.main()
