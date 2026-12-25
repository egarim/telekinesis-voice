"""Start the installed Orca with a speech service that makes no sound. What it says is in its own log."""
import runpy, sys
import speechd


class Quiet:
    def __init__(self, *a, **k): pass
    def list_output_modules(self): return ("quiet",)
    def list_synthesis_voices(self, *a, **k): return (("quiet", "en-us", "none"),)
    def get_output_module(self): return "quiet"
    def get_rate(self): return 0
    get_pitch = get_volume = get_rate
    def get_language(self): return "en-us"
    def __getattr__(self, name): return lambda *a, **k: None


speechd.SSIPClient = speechd.Speaker = Quiet
sys.argv[0] = "orca"
runpy.run_path("/usr/bin/orca", run_name="__main__")
