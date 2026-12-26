"""Where things live. Bakes and intermediate files go to ArtSource/.cache; set LARP_CACHE to keep them elsewhere."""
import os
ART = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); PROJECT = os.path.dirname(ART); ASSETS = PROJECT + '/Assets/Larpilla'; FONTS = ART + '/fonts'
CACHE = os.environ.get('LARP_CACHE', ART + '/.cache'); os.makedirs(CACHE, exist_ok=True)
