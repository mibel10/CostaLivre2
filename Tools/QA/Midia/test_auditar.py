from pathlib import Path
import unittest

from auditar import check, settings


class Policy(unittest.TestCase):
    def test_preserve_score(self):
        path = Path("Score/Shore.ogg")
        stereo = {"codec_name": "vorbis", "channels": 2}
        self.assertEqual([], check(path, stereo, (1, 0, 0, True)))
        self.assertTrue(check(path, stereo, (1, 0, 1, True)))
        self.assertTrue(check(path, {"codec_name": "opus", "channels": 2}, (1, 0, 0, True)))

    def test_positional(self):
        path = Path("CityAudio/Siren.ogg")
        self.assertEqual([], check(path, {"codec_name": "vorbis", "channels": 1}, (1, 0, 0, True)))
        self.assertTrue(check(path, {"codec_name": "vorbis", "channels": 2}, (1, 0, 0, True)))

    def test_loop(self):
        path = Path("Sfx2026/EngineSport.wav")
        pcm = {"codec_name": "pcm_s16le", "channels": 1, "sample_rate": "32000",
               "time_base": "1/32000", "duration_ts": 24899}
        self.assertEqual([], check(path, pcm, (0, 0, 1, True)))
        for stream, imported in [(pcm | {"duration_ts": 24898}, (0, 0, 1, True)),
                                 (pcm, (1, 0, 1, True)), (pcm, (0, 2, 1, True))]:
            self.assertTrue(check(path, stream, imported))

    def test_dialogue_and_overrides(self):
        wav = {"codec_name": "pcm_s16le", "channels": 1}
        path = Path("Falas/example.wav")
        meta = "  platformSettingOverrides: {}\n    compressionFormat: 1\n    loadType: 0\n  forceToMono: 0\n"
        self.assertEqual([], check(path, wav, settings(meta)))
        self.assertTrue(check(path, wav, settings(meta.replace("loadType: 0", "loadType: 2"))))
        self.assertTrue(check(path, wav, settings(meta.replace("platformSettingOverrides: {}", "platformSettingOverrides:"))))


if __name__ == "__main__":
    unittest.main()
