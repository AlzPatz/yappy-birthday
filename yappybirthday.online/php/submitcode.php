<?php

echo "TEST";
die();

/*
	require("common.php");
	require("security.php");
	require("data.php");

	$code = strval($_GET['code']);
	if(empty($code) {
		echo "INCORRECT_CODE";
		die();
	}

	$ip = $_SERVER['REMOTE_ADDR'];
    $datetime_now = new DateTime();
    CheckIPFlooding($db, $ip, $datetime_now);

    if($code == $code_check) {
    	echo $secret_message;
    }
    else {
    	echo "INCORRECT_CODE";
    }
	die();

*/
