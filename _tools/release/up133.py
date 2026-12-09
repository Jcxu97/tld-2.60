# V13.2 repack (RarityRework 1.3.3, 2.61 DlcUnlock in ultimate): upload only the full volumes or the ultimate set.
# The min package did not change. Usage: python up133.py quark full|ul  /  python up133.py baidu full|ul
import sys
sys.path.insert(0, r'D:\Github\tld--2.55\_tools\release')
import release as R

drive, key = sys.argv[1], sys.argv[2]
o = R.upload_targets
R.upload_targets = lambda keys: [t for t in o(['sb' if key == 'full' else 'ul']) if t[0] == key]
if drive == 'quark':
    R.upload([key])
else:
    import baidu_upload as B
    B.main()
