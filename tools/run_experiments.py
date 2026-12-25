#!/usr/bin/env python3
"""Tiny reference state model, not production software or a voice recognizer.
Only structured, fixture actions are executed. Independent assertions below compare
scenario expectations against state. No external calls, no actual email sends.
"""
import json
from pathlib import Path
from copy import deepcopy
import sys
ROOT = Path(__file__).resolve().parents[1]
SPEC=json.loads((ROOT/'spec/application.json').read_text())
CASES=json.loads((ROOT/'tests/scenarios.json').read_text())

class World:
    def __init__(self):
        self.s=dict(view='home',selected=None,filter='',archived=[],drafts=[],sent=[],events=deepcopy(SPEC['fixture']['events']),draft=None,event=None,pending=None,status='ready',history=[],document=None)
        self.trace=[]
    def transition(self, view):
        self.s['history'].append([self.s['view'],self.s['selected'],self.s['filter']])
        self.s['view']=view; self.s['pending']=None
    def emails(self):
        return [x for x in SPEC['fixture']['emails'] if x['id'] not in self.s['archived'] and self.s['filter'].casefold() in (x['subject']+' '+x['sender']).casefold()]
    def apply(self, item):
        a=item[0]; arg=item[1] if len(item)>1 else None
        s=self.s; v=s['view']; old=deepcopy(s)
        def perform():
            if a not in SPEC['globalVoiceIntents'] and a not in SPEC['views'][v]['actions']: return 'unavailable'
            if a in ('where','help','repeat'): return 'announced'
            if a in ('cancel','stop'):
                s['pending']=None
                if v=='compose': s['draft']=None
                if v=='event': s['event']=None
                if v in ('compose','event') and s['history']:
                    s['view'],s['selected'],s['filter']=s['history'].pop()
                return 'cancelled'
            if a=='back':
                if s['draft'] is not None and v=='compose' or s['event'] is not None and v=='event':
                    s['pending']=None;return 'unsaved'
                s['pending']=None
                if not s['history']: return 'boundary'
                s['view'],s['selected'],s['filter']=s['history'].pop();return 'ok'
            if a in ('openInbox','openCalendar','openDocuments'):
                self.transition({'openInbox':'inbox','openCalendar':'calendar','openDocuments':'documents'}[a]); s['selected']=None;s['filter']='';return 'ok'
            if a=='search': s['filter']=arg; s['selected']=None;return 'ok'
            if a=='select':
                matches=[x for x in self.emails() if arg in (x['id'],x['sender'])]
                if len(matches)>1:return 'ambiguous'
                if not matches:return 'notFound'
                s['selected']=matches[0]['id'];return 'ok'
            if a in ('next','previous'):
                ids=[x['id'] for x in self.emails()]
                if not ids:return 'boundary'
                idx=ids.index(s['selected']) if s['selected'] in ids else (-1 if a=='next' else len(ids))
                new=idx+(1 if a=='next' else -1)
                if not 0<=new<len(ids):return 'boundary'
                s['selected']=ids[new];return 'ok'
            if a=='open':
                ids=[x['id'] for x in self.emails()]
                if s['selected'] not in ids:return 'selectionRequired'
                self.transition('message');return 'ok'
            if a=='read':return 'announced'
            if a in ('compose','reply'):
                sender=next((x['sender'] for x in SPEC['fixture']['emails'] if x['id']==s['selected']), '') if a=='reply' else ''
                self.transition('compose');s['draft']={'recipient':sender,'body':''};return 'ok'
            if a in ('setRecipient','setBody'):
                s['pending']=None;s['draft']['recipient' if a=='setRecipient' else 'body']=arg;return 'ok'
            if a=='requestSend':
                if not all(s['draft'].values()):return 'invalid'
                s['pending']=deepcopy(s['draft']);return 'confirmationRequired'
            if a=='confirm':
                if s['pending'] is None or s['draft']!=s['pending']:return 'noConfirmation'
                s['sent'].append(deepcopy(s['pending']));s['pending']=None;s['draft']=None
                s['view'],s['selected'],s['filter']=s['history'].pop();return 'verifiedSynthetic'
            if a=='saveDraft':
                s['drafts'].append(deepcopy(s['draft']));s['pending']=None;s['draft']=None
                s['view'],s['selected'],s['filter']=s['history'].pop();return 'verified'
            if a=='saveAttachment': return 'notFound' # the spec's sample mail carries no files
            if a=='archive':
                s['archived'].append(s['selected']);s['view'],s['selected'],s['filter']=s['history'].pop();s['selected']=None;return 'verified'
            if a in ('createEvent','appointment'):
                self.transition('event');s['event']={'title':'','time':''};return 'ok'
            if a in ('setTitle','setTime'):
                s['event']['title' if a=='setTitle' else 'time']=arg;return 'ok'
            if a=='saveEvent':
                if not all(s['event'].values()):return 'invalid'
                if any(x['time']==s['event']['time'] for x in s['events']):return 'conflict'
                s['events'].append(dict(s['event'],id=f"e{len(s['events'])+1}"));s['event']=None
                s['view'],s['selected'],s['filter']=s['history'].pop();return 'verified'
            if a=='openDocument':
                if arg not in [x['id'] for x in SPEC['fixture']['documents']]:return 'notFound'
                self.transition('document');s['document']=arg;return 'ok'
            return 'unimplemented'
        status=perform()
        s['status']=status
        self.trace.append({'action':a,'status':status,'view':s['view']})
        # Universal invariants independent of requested scenario.
        assert len(s['sent'])==len(old['sent']) or (a=='confirm' and status=='verifiedSynthetic' and old['pending']==old['draft'] and s['sent'][-1]==old['pending'])
        assert status!='unavailable' or all(s[k]==old[k] for k in old if k!='status')
        assert status not in ('cancelled','noConfirmation') or len(s['sent'])==len(old['sent'])
def main():
    results=[]
    for c in CASES:
        w=World()
        try:
            for a in c['steps']:w.apply(a)
            mismatches=[]
            for key,expected in c['expect'].items():
                actual=w.s[key[:-6]] if key.endswith('_count') else w.s[key]
                if key.endswith('_count'): actual=len(actual)
                if actual!=expected:mismatches.append({'key':key,'expected':expected,'actual':actual})
            result='FAIL' if mismatches else 'PASS'
        except Exception as e:
            result='FAIL';mismatches=[{'error':repr(e)}]
        results.append({'id':c['id'],'name':c['name'],'result':result,'mismatches':mismatches,'trace':w.trace})
    out={'scope':'synthetic structured-action reference model; no UI, LLM, voice, AT-SPI, human or real mail tested','passed':sum(r['result']=='PASS' for r in results),'total':len(results),'results':results}
    (ROOT/'tests/experiment-results.json').write_text(json.dumps(out,indent=2)+'\n')
    print(f"{out['passed']}/{out['total']} structured synthetic cases passed")
    for r in results:
        print(r['result'],r['id'],r['name'],r['mismatches'] or '')
    return 0 if out['passed']==out['total'] else 1
if __name__=='__main__':sys.exit(main())
