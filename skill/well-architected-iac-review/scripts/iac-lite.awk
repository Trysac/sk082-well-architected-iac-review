# iac-lite.awk: heuristic SK082-R03 (unencrypted storage), R04 (open public access), R05 (no cost tags).
# Reads the given Terraform and Bicep files only; nothing is executed.
function add(ln, rule, msg, bucket) {
  total++
  fl[total] = curfile; fline[total] = ln; frule[total] = rule; fmsg[total] = msg; fbucket[total] = bucket
}
function isstore(t) {
  return t ~ /^(aws_s3_bucket|aws_ebs_volume|aws_efs_file_system|aws_db_instance|azurerm_storage_account|azurerm_managed_disk|microsoft\.storage\/storageaccounts|microsoft\.compute\/disks)$/
}
function istag(t) {
  return isstore(t) || t ~ /^(azurerm_postgresql_flexible_server|azurerm_mysql_flexible_server|azurerm_mssql_database|google_sql_database_instance|microsoft\.dbforpostgresql\/flexibleservers|microsoft\.dbformysql\/flexibleservers|microsoft\.sql\/servers\/databases|aws_instance|aws_lb|azurerm_linux_virtual_machine|azurerm_windows_virtual_machine|microsoft\.compute\/virtualmachines|google_compute_instance|azurerm_kubernetes_cluster|microsoft\.containerservice\/managedclusters)$/
}
function has_enc(b) {
  return b ~ /(encrypted|storage_encrypted|infrastructure_encryption_enabled|requireinfrastructureencryption|enable_disk_encryption)[ \t]*[:=][ \t]*true|kms_key_id|kms_key_arn|server_side_encryption_configuration|customer_managed_key|disk_encryption_set_id|diskencryptionsetid|default_kms_key_name|encryption[ \t]*[:=]?[ \t]*[{]/
}
function close_frame() {
  if (pub[depth] && !out[depth] && !r4done) {
    add(pub[depth], "SK082-R04", "public access is open: " pubtxt[depth], "")
    r4done = 1
  }
}
function finish(   rest) {
  if (rtype == "aws_s3_bucket_server_side_encryption_configuration") {
    rest = body
    while (match(rest, /aws_s3_bucket\.[a-z0-9_-]+/)) {
      enc[substr(rest, RSTART + 14, RLENGTH - 14)] = 1
      rest = substr(rest, RSTART + RLENGTH)
    }
  }
  if (isstore(rtype) && !has_enc(body)) {
    add(rline, "SK082-R03", "storage has no encryption configured", (rtype == "aws_s3_bucket") ? rname : "")
  }
  if (istag(rtype) && body !~ /(tags|labels)[ \t]*[:={]/) {
    add(rline, "SK082-R05", "resource has no cost allocation tags", "")
  }
}
FNR == 1 { inres = 0 }
{
  line = tolower($0)
  sub(/(^|[ \t])(#|\/\/).*$/, "", line)
  if (!inres) {
    kind = ""
    if (line ~ /^[ \t]*resource[ \t]+"[^"]+"[ \t]+"[^"]+"[ \t]*[{]/) {
      split(line, q, "\""); rtype = q[2]; rname = q[4]; kind = "tf"
    } else if (line ~ /^[ \t]*resource[ \t]+[a-z_][a-z0-9_]*[ \t]+'[^']+'[ \t]*=/ && line !~ /'[ \t]+existing[ \t]*=/ && line ~ /[{][ \t]*$/) {
      split(line, q, "'"); rtype = q[2]; sub(/@.*$/, "", rtype); split(line, w, " "); rname = w[2]; kind = "bicep"
    }
    if (kind != "") {
      inres = 1; depth = 1; body = ""; rline = FNR; curfile = FILENAME
      pub[1] = 0; out[1] = 0; r4done = (rtype ~ /egress/)
    }
    next
  }
  if (match(line, /0[.]0[.]0[.]0\/0|::\/0|source_?address_?prefix(es)?[ \t]*[:=][ \t]*[[]?[ \t]*["']\*["']|acl[ \t]*=[ \t]*"public-read|public_?network_?access(_enabled)?[ \t]*[:=][ \t]*(true|["']enabled["'])|publicly_accessible[ \t]*=[ \t]*true|allow_?(nested_items_to_be_public|blob_public_access|blobpublicaccess)[ \t]*[:=][ \t]*true/)) {
    if (!pub[depth]) { pub[depth] = FNR; pubtxt[depth] = substr(line, RSTART, RLENGTH) }
  }
  if (line ~ /direction[ \t]*[:=][ \t]*["']outbound["']|type[ \t]*[:=][ \t]*["']egress["']/) out[depth] = 1
  body = body " " line
  len = length(line)
  for (i = 1; i <= len; i++) {
    ch = substr(line, i, 1)
    if (ch == "{") {
      depth++; pub[depth] = 0; out[depth] = 0
      if (substr(line, 1, i - 1) ~ /egress[ \t"]*$/) out[depth] = 1
    } else if (ch == "}") {
      close_frame()
      depth--
      if (depth == 0) { finish(); inres = 0; break }
    }
  }
}
END {
  found = 0
  for (i = 1; i <= total; i++) {
    if (fbucket[i] == "" || !(fbucket[i] in enc)) {
      print fl[i] ":" fline[i] ": " frule[i] " " fmsg[i]
      found = 1
    }
  }
  exit found
}
