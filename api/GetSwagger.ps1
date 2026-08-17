$swaggerUrl = "http://localhost:10000/swagger/Version1Public/swagger.json"
$outputFile = "PublicVersion1.json"

Invoke-WebRequest -Uri $swaggerUrl -OutFile $outputFile