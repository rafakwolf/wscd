# Bash history settings for the devcontainer.
# Sourced from ~/.bashrc by postCreateCommand in devcontainer.json.
# HISTFILE lives inside the bind-mounted workspace so history survives
# container rebuilds as well as individual terminal sessions.

export HISTFILE=${HISTFILE:-/workspace/.devcontainer/.bash_history}
export HISTSIZE=10000
export HISTFILESIZE=20000
export HISTCONTROL=ignoredups:erasedups

# Append instead of overwriting, and flush after every command so that
# several terminals (and an abrupt container stop) do not lose entries.
shopt -s histappend
case "$PROMPT_COMMAND" in
  *"history -a"*) ;;
  *) PROMPT_COMMAND="history -a${PROMPT_COMMAND:+; $PROMPT_COMMAND}" ;;
esac
