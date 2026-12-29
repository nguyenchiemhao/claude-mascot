#!/bin/bash
# Setup script of a Claude Code cloud environment. It adds hooks that tell the Claude
# Mascot on your computer, through ntfy.sh, what each cloud session does: name of the
# event, session id, tool name, project folder, id and type of an agent. Prompts, code
# and answers stay out.
# The environment must allow the domain ntfy.sh.
# Input: none
# Output: always success, so that a session starts without the mascot too
mkdir -p ~/.claude
cat > ~/.claude/claude-mascot.py <<'HOOK'
import json, os, subprocess, sys, time

TOPIC = '__TOPIC__'
QUIET_SECONDS = 15 * 60


# Tells whether an event is news. ntfy.sh takes 250 messages a day, so tool calls count
# only when a question starts or ends, when work goes on after its end, or when there
# was no news for a while. The session and each agent have a file of their own.
# Input: event name, tool, file with the tool that waits for the user
# Output: boolean; the file is updated
def is_news(name, tool, state):
    waiting = open(state).read() if os.path.exists(state) else None
    if name in ('Stop', 'StopFailure', 'SubagentStop') or tool == 'SubagentHandback':
        if waiting is not None:
            os.remove(state)
        return name != 'PreToolUse'
    if name in ('PreToolUse', 'PermissionRequest'):
        if waiting == tool:
            return False
        waiting = tool
    elif name in ('PostToolUse', 'PostToolUseFailure'):
        is_quiet = waiting is None or time.time() - os.path.getmtime(state) > QUIET_SECONDS
        if waiting != tool and (waiting or not is_quiet):
            return False
        waiting = ''
    else:
        waiting = ''
    with open(state, 'w') as file:
        file.write(waiting)
    return True


# Sends one hook call to the mascot
# Input: none, the JSON is on standard input
# Output: none
def main():
    order = time.time_ns()
    hook = json.load(sys.stdin)
    session = os.environ.get('CLAUDE_CODE_REMOTE_SESSION_ID', '')
    folder = os.environ.get('CLAUDE_PROJECT_DIR') or hook.get('cwd', '')
    name = hook['hook_event_name']
    tool = hook.get('tool_name', '')
    agent = hook.get('agent_id', '')
    if session and is_news(name, tool, '/tmp/claude-mascot-' + session + '-' + agent):
        # ntfy.sh cuts empty fields off the end, so the folder comes last.
        fields = ['2', str(order), name, session, tool, agent, hook.get('agent_type', ''), os.path.basename(folder.rstrip('/')) or 'cloud']
        text = '\t'.join(field.replace('\t', ' ') for field in fields)
        subprocess.run(['curl', '-fsS', '-m', '10', '--retry', '2', '-o', '/dev/null', '--data-raw', text, 'https://ntfy.sh/' + TOPIC], check=True)


try:
    main()
except Exception as error:
    # Claude must work the same without the mascot.
    with open('/tmp/claude-mascot.log', 'a') as log:
        log.write(repr(error) + '\n')
HOOK
python3 - <<'SETUP' || true
import json, os

EVENTS = ['UserPromptSubmit', 'PreToolUse', 'PermissionRequest', 'PostToolUse', 'PostToolUseFailure', 'Stop', 'StopFailure', 'SubagentStart', 'SubagentStop', 'SessionEnd']
path = os.path.expanduser('~/.claude/settings.json')
command = 'python3 ' + os.path.expanduser('~/.claude/claude-mascot.py')
settings = {}
if os.path.exists(path):
    with open(path) as file:
        settings = json.load(file)
hooks = settings.setdefault('hooks', {})
for event in EVENTS:
    others = [group for group in hooks.get(event, []) if all(hook.get('command') != command for hook in group['hooks'])]
    matcher = 'AskUserQuestion|ExitPlanMode' if event == 'PreToolUse' else ''
    hooks[event] = others + [{'matcher': matcher, 'hooks': [{'type': 'command', 'command': command, 'async': True}]}]
with open(path + '.new', 'w') as file:
    json.dump(settings, file, indent=2)
os.replace(path + '.new', path)
SETUP
