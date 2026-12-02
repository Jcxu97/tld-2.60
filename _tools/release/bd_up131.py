# V13.1 Baidu: upload one package per run. Run bd_prep131.py first. Usage: python bd_up131.py sb | ul
import sys
sys.path.insert(0, r'D:\Github\tld--2.55\_tools\release')
import release as R, baidu_upload as B

key = sys.argv[1]
o = R.upload_targets
R.upload_targets = lambda keys: o([key])
B.main()
