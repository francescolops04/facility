import contextlib
import csv
import io
import json
import sys
import tempfile
import unittest
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import analizza_prove as a


def fixture(folder, session='synthetic', legacy=False):
    for number in range(1, 5 if legacy else 9):
        c = number-1 if legacy else a.LABELS[a.BASE[number-1]]
        side = 1 if c & 2 else -1
        hit = bool(c & 4)
        row = dict(session=session, number=number, targetSide=side, firstSide=side,
                   rendering=a.MODES[c & 1], outcome='found', seconds=15,
                   meters=10 + (2 if c & 1 else 0) + (3 if hit else 0))
        if not legacy:
            row.update(protocol=a.PROTOCOL, schemaVersion=2, expectedTrials=8,
                       schedule=0, assignedOrder=[a.LABELS[b] for b in a.BASE], condition=c,
                       distractorPlanned=hit, pipeSide=1 if hit else 0,
                       pipeTargetRelation=('same' if side==1 else 'opposite') if hit else 'none',
                       pipeHitSeconds=3 if hit else -1, firstSideSeconds=5,
                       pipeBeforeFirstSide=hit, pipePosition=dict(x=3.65,y=2.9,z=7.5))
        (folder / f'{session}-{number}.json').write_text(json.dumps(row))


class AnalysisTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.path = Path(self.tmp.name)
        fixture(self.path)

    def edit(self, key, value, number=1):
        p=self.path/f'synthetic-{number}.json'
        row=json.loads(p.read_text()); row[key]=value; p.write_text(json.dumps(row))

    def output(self):
        out=io.StringIO()
        with contextlib.redirect_stdout(out), contextlib.redirect_stderr(io.StringIO()):
            a.analizza([self.path])
        return list(csv.DictReader(io.StringIO(out.getvalue())))

    def test_effects(self):
        row=self.output()[0]
        self.assertEqual(row['delta_metri_Meta_meno_stereo'], '-2')
        self.assertEqual(row['delta_metri_colpo_meno_senza'], '3')
        self.assertEqual(row['interazione_metri'], '0')
        self.assertEqual(row['colpi_prima_svolta'], '4')

    def test_missing_and_timeout_no_distance_effect(self):
        (self.path/'synthetic-8.json').unlink()
        self.assertEqual(self.output()[0]['delta_metri_Meta_meno_stereo'], '')
        fixture(self.path)
        self.edit('outcome','timeout')
        self.assertEqual(self.output()[0]['delta_metri_Meta_meno_stereo'], '')
        self.assertEqual(self.output()[0]['timeout'], '1')

    def test_primary_scores_timeout_with_no_turn_and_reports_incomplete_blocks(self):
        self.edit("outcome", "timeout")
        self.edit("firstSide", 0)
        self.edit("firstSideSeconds", -1)
        self.edit("pipeBeforeFirstSide", False)
        row = self.output()[0]
        self.assertEqual(float(row["delta_prima_svolta_Meta_pp"]), -25)
        self.assertEqual(row["delta_metri_Meta_meno_stereo"], "")
        self.edit("outcome", "audio_error")
        self.assertEqual(self.output()[0]["delta_prima_svolta_Meta_pp"], "")

    def test_legacy_and_new_separate(self):
        fixture(self.path,'old',True)
        rows=self.output()
        self.assertEqual({r['protocollo'] for r in rows}, {a.PROTOCOL,'legacy-4'})
        self.assertTrue(all(r['delta_metri_Meta_meno_stereo']=='-2' for r in rows))

    def test_invalid_fields(self):
        for key,value in [('condition',0),('number',True),('meters',float('nan')),
                          ('targetSide',-1),('distractorPlanned',False),
                          ('pipeHitSeconds',-1),('assignedOrder',list(range(8))),('schemaVersion',True)]:
            with self.subTest(key=key):
                fixture(self.path); self.edit(key,value)
                with self.assertRaises(ValueError): a.load([self.path])

    def test_no_hit_must_not_fire(self):
        # Trial 3 in order 0 is condition 1, without a hit.
        self.edit('pipeHitSeconds',3,3)
        with self.assertRaises(ValueError): a.load([self.path])

    def test_duplicates(self):
        source=self.path/'synthetic-1.json'
        duplicate=self.path/'copy.json'; duplicate.write_text(source.read_text())
        self.assertEqual(len(a.load([self.path])[0]),8)
        row=json.loads(duplicate.read_text());row['meters']=100;duplicate.write_text(json.dumps(row))
        with self.assertRaises(ValueError): a.load([self.path])

    def test_late_hit_is_reported(self):
        self.edit('pipeHitSeconds',6);self.edit('pipeBeforeFirstSide',False)
        self.assertEqual(self.output()[0]['colpi_senza_precedenza_confermata'],'1')

    def test_protocol_cannot_mix_in_one_session(self):
        self.edit('protocol','unknown')
        with self.assertRaises(ValueError): a.load([self.path])
        fixture(self.path)
        row=json.loads((self.path/'synthetic-1.json').read_text())
        for key in ('protocol','schemaVersion','expectedTrials','assignedOrder','condition'):
            row.pop(key)
        row['number']=2
        (self.path/'mixed.json').write_text(json.dumps(row))
        with self.assertRaises(ValueError): a.load([self.path])

    def test_legacy_duplicate_conditions_rejected(self):
        folder=self.path/'legacy';folder.mkdir();fixture(folder,'old',True)
        p=folder/'old-2.json';row=json.loads(p.read_text());row['rendering']=a.MODES[0];p.write_text(json.dumps(row))
        with self.assertRaises(ValueError): a.load([folder])

    def test_bad_event_timeline(self):
        for key,value in [('firstSideSeconds',-1),('pipeHitSeconds',16),('firstSideSeconds',float('inf'))]:
            with self.subTest(key=key):
                fixture(self.path);self.edit(key,value)
                with self.assertRaises(ValueError): a.load([self.path])

    def test_schedule_balance(self):
        orders=[[a.LABELS[(b+o)%8] for b in a.BASE] for o in range(8)]
        self.assertTrue(all(sorted(row)==list(range(8)) for row in orders))
        self.assertTrue(all(sorted(row[i] for row in orders)==list(range(8)) for i in range(8)))
        pairs=[(r[i],r[i+1]) for r in orders for i in range(7)]
        self.assertEqual(len(set(pairs)),56)


if __name__=='__main__': unittest.main()
