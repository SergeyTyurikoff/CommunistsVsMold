import sys
import unittest
sys.dont_write_bytecode=True
from art_profile_report import summarize


def sample(chapter='1',cache='False',median=8,p95=11,max_ms=20):
    return f'G1ART sample chapter={chapter} scene=01.01 cache={cache} textures=7 cached_native_bytes=200 unity_allocated_bytes=300 median_ms={median} p95_ms={p95} max_ms={max_ms} sweep=False'


class ReportTests(unittest.TestCase):
    def test_isolate_chapters_and_modes(self):
        r=summarize([sample(),sample(median=10,p95=12,max_ms=30),sample(chapter='2'),sample(cache='True')])
        self.assertEqual(len(r['windows']),3)
        row=r['windows'][0];self.assertEqual(row['median_of_window_medians_ms'],9)
        self.assertEqual(row['worst_window_p95_ms'],12);self.assertEqual(row['max_sampled_frame_ms'],30)
    def test_keep_load_and_trim(self):
        r=summarize([sample(),'G1ART load name=wagon size=1672x941 format=DXT1 native_bytes=789184','G1ART trim chapter=6 removed=4 kept=9'])
        self.assertEqual(r['latest_load_by_name']['wagon']['format'],'DXT1');self.assertEqual(r['trim_events'][0]['removed'],'4')
        self.assertEqual(summarize([sample(),*["G1ART load name=wagon size=1672x941 format=DXT1 native_bytes=789184"]*2])['load_counts']['wagon'],2)
    def test_sweep_requires_unique_boundary(self):
        trim='G1ART trim chapter=6 boundary=2 removed=4 kept=9'
        sweep='G1ART sweep chapter=6 boundary=2 state=deferred'
        next_trim='G1ART trim chapter=7 boundary=3 removed=0 kept=9'
        started='G1ART sweep chapter=7 boundary=3 state=started'
        result=summarize([sample(),trim,sweep,next_trim,started])
        self.assertEqual([x['state'] for x in result['sweep_events']],['deferred','started'])
        for rows in ([sweep], [trim,sweep,sweep], [trim,sweep,started], [trim,trim]):
            with self.assertRaises(ValueError): summarize([sample(),*rows])

    def test_fail_missing_malformed_or_invalid(self):
        for rows in ([],['G1ART sample chapter=1'],[sample(median=20,p95=1)]):
            with self.assertRaises(ValueError): summarize(rows)


if __name__=='__main__': unittest.main()
