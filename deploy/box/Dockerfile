# A host in a box, for the rehearsal alone (PLAN-13 section 3.14). It has what an owner gives a host: a Docker
# engine, an SSH server, Python, and one account that may use Docker. No environment runs it.
FROM docker:29-dind@sha256:2e5afaf0dca61bfd7da2939d4d446772b9fdcd2f9da0d18a4613d4a454dfb30c
RUN apk add --no-cache openssh-server python3 \
    && adduser -D -s /bin/sh owner \
    && { grep -q '^docker:' /etc/group || addgroup docker; } \
    && addgroup owner docker \
    && sed -i 's/^owner:!/owner:*/' /etc/shadow \
    && printf '%s\n' 'PasswordAuthentication no' 'PermitRootLogin no' 'AllowUsers owner' >> /etc/ssh/sshd_config
COPY start.sh /start.sh
# Its keys are made when it starts, so none lies in the image.
ENTRYPOINT ["sh", "/start.sh"]
