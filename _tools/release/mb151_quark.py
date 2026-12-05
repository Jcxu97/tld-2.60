# MoreBunkers 1.5.1 (furniture no longer goes into the backpack): replace the v1.5 zip in Quark 3_功能mods 选装.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import release as R

SUB = '2a0f0b00d603426985a5f93326c2166d'
MB = r'C:\Users\82077\Desktop\TLD\零散MODS\MoreBunkers-v1.5.1_更多地堡三个新地堡_适配2.60_解压到游戏根目录.zip'
OLD_MB = 'MoreBunkers-v1.5_更多地堡三个新地堡_适配2.60_解压到游戏根目录.zip'

R.net_folders = lambda v: {'xz': (SUB, '3_功能mods 选装', [OLD_MB])}
R.upload_targets = lambda keys: [('xz', [MB])]
R.upload(['xz'])
